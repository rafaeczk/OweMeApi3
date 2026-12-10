#:property Nullable=enable
#:property ImplicitUsings=enable

using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

var isHookMode = args.Contains("--hook", StringComparer.OrdinalIgnoreCase);

if (isHookMode)
{
    try
    {
        var raw = Console.In.ReadToEnd();
        if (!string.IsNullOrWhiteSpace(raw))
        {
            using var doc = JsonDocument.Parse(raw);
            if (doc.RootElement.TryGetProperty("toolCall", out var toolCall) &&
                toolCall.TryGetProperty("args", out var toolArgs))
            {
                string? targetPath = null;
                foreach (var prop in toolArgs.EnumerateObject())
                {
                    if (prop.Name.Equals("path", StringComparison.OrdinalIgnoreCase) &&
                        prop.Value.ValueKind == JsonValueKind.String)
                    {
                        targetPath = prop.Value.GetString();
                        break;
                    }
                }

                if (!string.IsNullOrWhiteSpace(targetPath) &&
                    Regex.IsMatch(targetPath, @"([\\/])(Entities|DAL)([\\/]).*\.cs$", RegexOptions.IgnoreCase))
                {
                    var repoRoot = FindRepoRoot(AppContext.BaseDirectory, Directory.GetCurrentDirectory());
                    if (repoRoot is not null)
                    {
                        DiagramGenerator.Run(repoRoot, quiet: true);
                    }
                }
            }
        }
    }
    catch
    {
        // Never fail the agent tool loop on hook errors
    }

    Console.WriteLine("{}");
    return 0;
}

var rootArg = args.FirstOrDefault(a => !a.StartsWith("--", StringComparison.Ordinal));
var resolvedRoot = rootArg is not null
    ? Path.GetFullPath(rootArg)
    : FindRepoRoot(Directory.GetCurrentDirectory(), AppContext.BaseDirectory)
      ?? Directory.GetCurrentDirectory();

DiagramGenerator.Run(resolvedRoot, quiet: false);
return 0;

static string? FindRepoRoot(params string[] startDirs)
{
    foreach (var start in startDirs)
    {
        var dir = new DirectoryInfo(start);
        while (dir is not null)
        {
            if (Directory.Exists(Path.Combine(dir.FullName, ".git")) ||
                File.Exists(Path.Combine(dir.FullName, "OweMeApi3.slnx")))
            {
                return dir.FullName;
            }
            dir = dir.Parent;
        }
    }
    return null;
}

sealed record PropertyMeta(string Name, string CsType, string CleanType, bool IsNullable);

sealed record RawRelation(string Kind, string SourceOrParent, string TargetOrCollection, string FkProp);

sealed record RenderedRelation(string ParentTable, string ChildTable, string Cardinality, string Label);

sealed class EntityRecord
{
    public required string Schema { get; init; }
    public required string EntityName { get; init; }
    public required string DbSetName { get; init; }
    public required string TableName { get; init; }
    public Dictionary<string, PropertyMeta> Props { get; } = new(StringComparer.Ordinal);
    public HashSet<string> IgnoredProps { get; } = new(StringComparer.Ordinal);
    public HashSet<string> PkProps { get; } = new(StringComparer.Ordinal);
    public HashSet<string> UkProps { get; } = new(StringComparer.Ordinal);
    public HashSet<string> FkProps { get; } = new(StringComparer.Ordinal);
    public HashSet<string> FixedLengthProps { get; } = new(StringComparer.Ordinal);
    public HashSet<string> ConvertedProps { get; } = new(StringComparer.Ordinal);
    public List<RawRelation> RawRelations { get; } = [];
}

static class DiagramGenerator
{
    private static readonly string[] SchemaOrder = ["accounts", "friends", "groups", "ledger"];

    private static readonly (Regex Pattern, string Target)[] LogicalTargets =
    [
        (new Regex(@"^(Account.*Id|.*AccountId|AddedBy)$", RegexOptions.Compiled), "Account"),
        (new Regex(@"^(.*GroupId)$", RegexOptions.Compiled), "Group"),
        (new Regex(@"^(.*MemberId)$", RegexOptions.Compiled), "GroupMember"),
    ];

    public static void Run(string repoRoot, bool quiet)
    {
        var outputPath = Path.Combine(repoRoot, "diagram.txt");

        // 1. Discover all DbContexts in OweMe.Modules.*.Core/DAL/
        var dbContextFiles = Directory
            .EnumerateFiles(repoRoot, "*DbContext.cs", SearchOption.AllDirectories)
            .Where(f => !Regex.IsMatch(f, @"[\\/](bin|obj)[\\/]") &&
                        Regex.IsMatch(f, @"OweMe\.Modules\.[^\\/]+\.Core[\\/]DAL[\\/]"))
            .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var moduleEntities = new List<EntityRecord>();
        var candidatesByEntity = new Dictionary<string, List<EntityRecord>>(StringComparer.Ordinal);

        foreach (var ctxFile in dbContextFiles)
        {
            var ctxContent = File.ReadAllText(ctxFile, Encoding.UTF8);
            var dalDir = Path.GetDirectoryName(ctxFile)!;
            var moduleDir = Path.GetDirectoryName(dalDir)!;

            var schemaMatch = Regex.Match(ctxContent, @"HasDefaultSchema\s*\(\s*""([^""]+)""\s*\)");
            var schema = schemaMatch.Success ? schemaMatch.Groups[1].Value : "public";

            var dbSetMatches = Regex.Matches(ctxContent, @"public\s+DbSet<([A-Za-z0-9_]+)>\s+([A-Za-z0-9_]+)\s*\{");
            foreach (Match m in dbSetMatches)
            {
                var entityName = m.Groups[1].Value;
                var dbSetName = m.Groups[2].Value;

                if (entityName == "OutboxMessage")
                    continue;

                var record = new EntityRecord
                {
                    Schema = schema,
                    EntityName = entityName,
                    DbSetName = dbSetName,
                    TableName = ToUpperSnakeCase(dbSetName),
                };

                var entityFile = Path.Combine(moduleDir, "Entities", $"{entityName}.cs");
                var configFile = Path.Combine(moduleDir, "DAL", "Configurations", $"{entityName}Configuration.cs");

                ParseEntityFile(entityFile, record);
                ParseConfigFile(configFile, record);

                moduleEntities.Add(record);
                if (!candidatesByEntity.TryGetValue(entityName, out var list))
                {
                    list = [];
                    candidatesByEntity[entityName] = list;
                }
                list.Add(record);
            }
        }

        // 2. Resolve canonical entity per EntityName (deduplicate read-model projections)
        var orderedRecords = moduleEntities
            .OrderBy(r =>
            {
                var idx = Array.IndexOf(SchemaOrder, r.Schema);
                return idx < 0 ? 999 : idx;
            })
            .ThenBy(r => r.EntityName, StringComparer.Ordinal)
            .ToList();

        var canonicalEntities = new Dictionary<string, EntityRecord>(StringComparer.Ordinal);
        var canonicalOrder = new List<EntityRecord>();

        foreach (var rec in orderedRecords)
        {
            if (canonicalEntities.ContainsKey(rec.EntityName))
                continue;

            var best = candidatesByEntity[rec.EntityName]
                .OrderByDescending(c => c.Schema.Equals(c.DbSetName, StringComparison.OrdinalIgnoreCase))
                .ThenByDescending(c => c.Props.Count)
                .First();

            canonicalEntities[rec.EntityName] = best;
            canonicalOrder.Add(best);
        }

        // Remove ignored and navigation properties
        var knownEntityNames = new HashSet<string>(canonicalEntities.Keys, StringComparer.Ordinal);
        foreach (var entity in canonicalOrder)
        {
            var toRemove = entity.Props
                .Where(kv => entity.IgnoredProps.Contains(kv.Key) || knownEntityNames.Contains(kv.Value.CleanType))
                .Select(kv => kv.Key)
                .ToList();

            foreach (var key in toRemove)
                entity.Props.Remove(key);
        }

        // 3. Build relationships (intra-module EF Core + cross-module logical FKs)
        var relations = new List<RenderedRelation>();
        var relationKeys = new HashSet<string>(StringComparer.Ordinal);

        void AddRelation(string parentTable, string childTable, string cardinality, string label, string fkKey)
        {
            if (relationKeys.Add(fkKey))
                relations.Add(new RenderedRelation(parentTable, childTable, cardinality, label));
        }

        foreach (var entity in canonicalOrder)
        {
            foreach (var rel in entity.RawRelations)
            {
                if (rel.Kind == "HasOne" && canonicalEntities.TryGetValue(rel.TargetOrCollection, out var target))
                {
                    var isNullable = entity.Props.TryGetValue(rel.FkProp, out var fkProp) && fkProp.IsNullable;
                    var isUnique = entity.UkProps.Contains(rel.FkProp);
                    var card = GetCardinality(isNullable, isUnique);
                    AddRelation(target.TableName, entity.TableName, card, ToSnakeCase(rel.FkProp), $"{entity.EntityName}.{rel.FkProp}");
                }
                else if (rel.Kind == "HasMany")
                {
                    var child = canonicalOrder.FirstOrDefault(c =>
                        c.Schema == entity.Schema &&
                        c.EntityName != entity.EntityName &&
                        c.Props.ContainsKey(rel.FkProp));

                    if (child is not null)
                    {
                        child.FkProps.Add(rel.FkProp);
                        AddRelation(entity.TableName, child.TableName, "||--|{", ToSnakeCase(rel.FkProp), $"{child.EntityName}.{rel.FkProp}");
                    }
                }
            }
        }

        foreach (var entity in canonicalOrder)
        {
            foreach (var (propName, prop) in entity.Props)
            {
                var fkKey = $"{entity.EntityName}.{propName}";
                if (relationKeys.Contains(fkKey) || propName == "Id")
                    continue;

                var isIdLike = prop.CleanType == "Guid" || prop.CleanType.EndsWith("Id", StringComparison.Ordinal);
                if (!isIdLike)
                    continue;

                EntityRecord? matchedTarget = null;
                foreach (var (pattern, targetName) in LogicalTargets)
                {
                    if (pattern.IsMatch(propName) &&
                        targetName != entity.EntityName &&
                        canonicalEntities.TryGetValue(targetName, out var target))
                    {
                        matchedTarget = target;
                        break;
                    }
                }

                if (matchedTarget is null)
                {
                    var idMatch = Regex.Match(propName, @"([A-Za-z0-9_]+)Id$");
                    if (idMatch.Success)
                    {
                        var stem = idMatch.Groups[1].Value;
                        foreach (var (candName, candEntity) in canonicalEntities)
                        {
                            if (candName != entity.EntityName && stem.EndsWith(candName, StringComparison.Ordinal))
                            {
                                matchedTarget = candEntity;
                                break;
                            }
                        }
                    }
                }

                if (matchedTarget is not null)
                {
                    entity.FkProps.Add(propName);
                    var card = GetCardinality(prop.IsNullable, entity.UkProps.Contains(propName));
                    AddRelation(matchedTarget.TableName, entity.TableName, card, ToSnakeCase(propName), fkKey);
                }
            }
        }

        // 4. Render Mermaid erDiagram
        var sb = new StringBuilder();
        sb.Append("erDiagram\n");

        foreach (var rel in relations)
            sb.Append($"    {rel.ParentTable} {rel.Cardinality} {rel.ChildTable} : {rel.Label}\n");

        sb.Append('\n');

        foreach (var entity in canonicalOrder)
        {
            sb.Append($"    {entity.TableName} {{\n");
            foreach (var (propName, prop) in entity.Props)
            {
                var colName = ToSnakeCase(propName);
                var colType = MapCSharpType(
                    prop.CsType,
                    entity.FixedLengthProps.Contains(propName),
                    entity.ConvertedProps.Contains(propName));

                var keys = new List<string>(3);
                if (entity.PkProps.Contains(propName)) keys.Add("PK");
                if (entity.FkProps.Contains(propName)) keys.Add("FK");
                if (entity.UkProps.Contains(propName)) keys.Add("UK");

                var keySuffix = keys.Count > 0 ? " " + string.Join(",", keys) : "";
                var comment = prop.IsNullable ? " \"nullable\"" : "";

                sb.Append($"        {colType} {colName}{keySuffix}{comment}\n");
            }
            sb.Append("    }\n");
        }

        var newContent = sb.ToString();
        var existingContent = File.Exists(outputPath)
            ? File.ReadAllText(outputPath, Encoding.UTF8).Replace("\r\n", "\n")
            : "";

        if (!string.Equals(newContent, existingContent, StringComparison.Ordinal))
        {
            File.WriteAllText(outputPath, newContent, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            if (!quiet)
                Console.WriteLine("[diagram] Updated diagram.txt");
        }
    }

    private static void ParseEntityFile(string entityFile, EntityRecord record)
    {
        if (!File.Exists(entityFile))
            return;

        var content = File.ReadAllText(entityFile, Encoding.UTF8);

        var baseMatch = Regex.Match(content, $@"class\s+{Regex.Escape(record.EntityName)}\s*:\s*AggregateRoot<([^>]+)>");
        if (baseMatch.Success)
        {
            var idType = baseMatch.Groups[1].Value.Trim();
            record.Props["Id"] = new PropertyMeta("Id", idType, idType.TrimEnd('?'), idType.EndsWith('?'));
        }

        var propMatches = Regex.Matches(content, @"public\s+([A-Za-z0-9_<>,\s\?]+?)\s+([A-Za-z0-9_]+)\s*\{\s*get;");
        foreach (Match pm in propMatches)
        {
            var pType = pm.Groups[1].Value.Trim();
            var pName = pm.Groups[2].Value.Trim();

            if (Regex.IsMatch(pType, @"^(ICollection|IReadOnlyCollection|IList|List|HashSet|IEnumerable)<"))
                continue;

            var isNullable = pType.EndsWith('?');
            var cleanType = pType.TrimEnd('?');
            record.Props[pName] = new PropertyMeta(pName, pType, cleanType, isNullable);
        }
    }

    private static void ParseConfigFile(string configFile, EntityRecord record)
    {
        if (!File.Exists(configFile))
            return;

        var content = File.ReadAllText(configFile, Encoding.UTF8);

        foreach (Match m in Regex.Matches(content, @"builder\.Ignore\s*\(\s*\w+\s*=>\s*\w+\.([A-Za-z0-9_]+)\s*\)"))
            record.IgnoredProps.Add(m.Groups[1].Value);

        foreach (Match m in Regex.Matches(content, @"builder\.HasKey\s*\(\s*\w+\s*=>\s*\w+\.([A-Za-z0-9_]+)\s*\)"))
            record.PkProps.Add(m.Groups[1].Value);

        foreach (Match m in Regex.Matches(content, @"builder\.HasKey\s*\(\s*\w+\s*=>\s*new\s*\{([^}]+)\}\s*\)"))
        {
            foreach (Match part in Regex.Matches(m.Groups[1].Value, @"\w+\.([A-Za-z0-9_]+)"))
                record.PkProps.Add(part.Groups[1].Value);
        }

        foreach (Match m in Regex.Matches(content, @"builder\.HasIndex\s*\(\s*\w+\s*=>\s*\w+\.([A-Za-z0-9_]+)\s*\)\s*\.IsUnique\s*\(\s*\)"))
            record.UkProps.Add(m.Groups[1].Value);

        foreach (Match m in Regex.Matches(content, @"builder\.Property\s*\(\s*\w+\s*=>\s*\w+\.([A-Za-z0-9_]+)\s*\)([^;]*);"))
        {
            var pName = m.Groups[1].Value;
            var chain = m.Groups[2].Value;
            if (Regex.IsMatch(chain, @"\.IsFixedLength\s*\("))
                record.FixedLengthProps.Add(pName);
            if (Regex.IsMatch(chain, @"\.HasConversion\s*\("))
                record.ConvertedProps.Add(pName);
        }

        foreach (Match m in Regex.Matches(
            content,
            @"builder\.HasOne\s*\(\s*\w+\s*=>\s*\w+\.([A-Za-z0-9_]+)\s*\)\s*\.WithMany\s*\([^)]*\)\s*\.HasForeignKey\s*\(\s*\w+\s*=>\s*\w+\.([A-Za-z0-9_]+)\s*\)"))
        {
            var navName = m.Groups[1].Value;
            var fkName = m.Groups[2].Value;
            record.FkProps.Add(fkName);
            if (record.Props.TryGetValue(navName, out var navProp))
            {
                record.RawRelations.Add(new RawRelation("HasOne", record.EntityName, navProp.CleanType, fkName));
            }
        }

        foreach (Match m in Regex.Matches(
            content,
            @"builder\.HasMany\s*\(\s*\w+\s*=>\s*\w+\.([A-Za-z0-9_]+)\s*\)\s*\.WithOne\s*\(([^)]*)\)\s*\.HasForeignKey\s*\(\s*\w+\s*=>\s*\w+\.([A-Za-z0-9_]+)\s*\)"))
        {
            var colNav = m.Groups[1].Value;
            var fkName = m.Groups[3].Value;
            record.RawRelations.Add(new RawRelation("HasMany", record.EntityName, colNav, fkName));
        }
    }

    private static string GetCardinality(bool isNullable, bool isUnique) =>
        (isNullable, isUnique) switch
        {
            (true, true) => "|o--o|",
            (true, false) => "|o--o{",
            (false, true) => "||--o|",
            (false, false) => "||--o{",
        };

    private static string ToSnakeCase(string name)
    {
        if (string.IsNullOrEmpty(name)) return name;
        var s = Regex.Replace(name, @"([a-z0-9])([A-Z])", "$1_$2");
        s = Regex.Replace(s, @"([A-Z]+)([A-Z][a-z])", "$1_$2");
        return s.ToLowerInvariant();
    }

    private static string ToUpperSnakeCase(string name) => ToSnakeCase(name).ToUpperInvariant();

    private static string MapCSharpType(string csType, bool isFixedLength, bool hasConversion)
    {
        var clean = csType.Trim().TrimEnd('?');
        return clean switch
        {
            "Guid" => "uuid",
            _ when clean.EndsWith("Id", StringComparison.Ordinal) => "uuid",
            "string" => isFixedLength ? "char" : "string",
            "int" or "Int32" => "int",
            "long" or "Int64" => "bigint",
            "short" or "Int16" => "smallint",
            "decimal" or "Decimal" => "decimal",
            "double" or "float" => "float",
            "bool" or "Boolean" => "boolean",
            "DateTime" or "DateTimeOffset" => "timestamp",
            "DateOnly" => "date",
            "TimeOnly" or "TimeSpan" => "time",
            _ => hasConversion ? "string" : clean.ToLowerInvariant(),
        };
    }
}
