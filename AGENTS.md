# Project Instructions

## Required project documents

Before planning, implementing, reviewing, or testing gameplay code, read and follow both documents:

- `docs/三人反转牌_V1.1正式规则书.md`
- `docs/制作步骤.md`

The formal rulebook is the authoritative gameplay specification. If code, tests, UI behavior, AI behavior, or other documents conflict with it, stop and resolve the specification conflict before implementation.

The production guide defines the required architecture, development order, tests, validation, and definition of done. Work should follow its milestones unless the user explicitly changes the scope.

## Working rules

- 回答应客观，不迎合用户。
- Preserve Unity `.meta` files when moving or renaming assets.
- Do not edit generated `Library`, `Temp`, `Logs`, `UserSettings`, `.csproj`, or `.sln` content.
- Keep the gameplay rule core independent from Unity scenes and presentation code.
- Add or update automated tests whenever gameplay rules change.
- Do not give AI access to hidden player information.
- Do not upgrade the Unity editor or package versions without explicit approval.
- When pushing changes, use a concise English commit message.
