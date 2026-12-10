## diagram.txt

`diagram.txt` (Mermaid `erDiagram`) is auto-generated from EF Core `DbContext`, `Entities`, and `DAL/Configurations` files via `scripts/update-diagram.cs`.

Rules:
- Do not hand-edit `diagram.txt`; update the EF Core entities/configurations instead.
- `.agents/hooks.json` automatically runs `dotnet run ../scripts/update-diagram.cs -- --hook` after `edit_file` / `write_file` on `Entities/` or `DAL/` `.cs` files.
- If you modify EF Core entities, configurations, or `DbContext` files via shell commands (or add/delete files), run `dotnet run scripts/update-diagram.cs` before finishing your response so `diagram.txt` stays current.
