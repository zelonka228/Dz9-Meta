# Boundary rules

## Можна редагувати руками

- `task4/example_files/runtime/OrderRuntimeExtensions.cs` — ручні helper-методи поверх generated runtime.
- `task1/warehouse_flow_fsm.json`, `task2/support_ticket_fsm.json`, `task3/payment_retry_fsm_v1.json`, `task3/payment_retry_fsm_v2.json`, `task5/models/*.json` — DSL-моделі, тобто вхід генератора.
- `task3/regeneration_report.md`, `task4/project_tree.md`, `task4/boundary_rules.md`, `task5/README.md`, кореневий `README.md` — документація і звіти.
- `task1/Codegen.cs`, `task2/TestCodegen.cs`, `task5/Program.cs` — handwritten generators/CLI.

## Не можна редагувати руками

- `task1/GeneratedWarehouseRuntime.cs` — результат запуску `task1/Codegen.cs`.
- `task2/GeneratedSupportTests.cs` — результат запуску `task2/TestCodegen.cs`.
- `task3/generated_before/*.cs` і `task3/generated_after/*.cs` — результат регенерації для diff-аналізу.
- `task5/generated/*.cs` — результат запуску CLI.
- Будь-який файл із префіксом `Generated` вважається власністю генератора.

## Правило регенерації

Якщо треба змінити поведінку FSM, змінюється JSON DSL або генератор, після чого generated-файли перезаписуються командою генерації. Ручні виправлення всередині `Generated*.cs` не зберігаються і не вважаються джерелом правди.
