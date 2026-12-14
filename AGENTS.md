# One Man Army

The Unity project is in `OneManArmy/`. Use Unity **6000.3.30f1** and Universal Render Pipeline (URP). Keep the editor version and render pipeline unchanged unless the developer requests a migration.

## Working in this repository

- Run commands exclusively in PowerShell with native Windows tools. Never use Bash, Git Bash, WSL, sh, zsh, or related scripts.
- Respect existing work. Keep changes within the requested scope. Avoid speculative features, placeholder systems and unnecessary packages.
- Check package resolution and compilation in the pinned Unity editor. For scene changes verify serialized references, missing scripts and runtime behaviour. Keep temporary validation tools, test assemblies and custom editors out of the project unless the developer explicitly requests them. Use a disposable project copy for temporary checks. Report checks actually run and any gaps.
- Never commit or push without direct developer instructions. Do not rewrite history on your own.
- Use `tag: short description` for commits. Allowed tags are `init`, `feat`, `tweak`, `fix`, `refactor` and `perf`. Write the description in English in the imperative mood with no final period.

## Project layout

- `Assets/_Presentation/{Scenes,Prefabs,Materials,Configs}` holds game content.
- `Assets/_Source` holds all first-party C#. Keep one top-level folder per functional namespace.
- `CoreSystem` owns startup, dependency injection and game state. `PlayerSystem` owns controls, movement and the camera. `CombatSystem` owns health, damage and shared combat contracts. `WeaponSystem` owns targeting, weapons, attacks and projectiles. `EnemySystem` owns enemy behaviour, creation, wave scheduling, spawning and reuse.
- `Assets/_Support` holds supporting project resources. Manage third-party packages through Unity Package Manager under `Packages`. Keep Unity metadata with assets.

## Architecture and style

- Use a modular monolith with clear dependency direction, small public surfaces and independently testable logic. Follow SOLID, KISS, YAGNI and DRY. Prefer composition over inheritance and separate simulation from visual feedback.
- Balance namespace count with cohesion. Use shallow English names ending in `System` for independent functional areas. Justify a new system by its responsibility and dependency boundaries. Class count alone is insufficient. Use subfolders within the same namespace for small mechanisms, components, patterns, interfaces, configs and factories. Avoid separate namespaces for each of these.
- Wire dependencies at the bootstrapper through VContainer. Prefer constructor injection, explicit serialized scene references and scoped singleton lifetimes for shared services. Avoid global singletons, service locators, global event buses and scene searches for dependencies.
- Use state machines for transitions, local events for observation, factories and Unity object pools for repeated creation, and strategies for genuinely different behaviour. Unsubscribe and reset reusable state. Add a facade only when it simplifies a complex subsystem. Avoid redundant interfaces or a framework over Unity.
- Use clear English names. Classes, methods, properties and events use PascalCase, interfaces use IPascalCase, private fields use _camelCase and locals use camelCase. Name configuration ScriptableObjects NameConfig. Name events after the change, e.g. HealthChanged or Died.
- Expose tuning through the Inspector. Keep shared configuration assets separate from per-instance runtime state. Avoid unnecessary allocations, LINQ and repeated searches in hot loops.
