# Project tree

```text
task4/
├── project_tree.md
├── boundary_rules.md
└── example_files/
    ├── generated/
    │   └── GeneratedOrderRuntime.cs
    └── runtime/
        └── OrderRuntimeExtensions.cs
```

Правило структури:

- `example_files/generated/` містить тільки файли, які перезаписуються генератором.
- `example_files/runtime/` містить ручний код, який розширює generated runtime без редагування generated-файлів.
- DSL-моделі залишаються входом генерації і можуть редагуватися руками.
