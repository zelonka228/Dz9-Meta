# Task 3: regeneration report

## Зміна у DSL

У `payment_retry_fsm_v1.json` після стану `Failed` був тільки шлях:

```json
{ "from": "Failed", "event": "schedule_retry", "to": "RetryScheduled" }
```

У `payment_retry_fsm_v2.json` додано новий стан `ManualReview`, події `send_to_review` і `approve`, а також два transitions:

```json
{ "from": "Failed", "event": "send_to_review", "to": "ManualReview" }
{ "from": "ManualReview", "event": "approve", "to": "Processing" }
```

Також додано invalid-перевірку:

```json
{ "from": "ManualReview", "event": "retry" }
```

## Які generated-файли змінилися

Після регенерації змінилися файли у `generated_after/` порівняно з `generated_before/`:

- `GeneratedPaymentRetryRuntime.cs`
  - у `TransitionMap` з'явився рядок `("Failed", "send_to_review") -> "ManualReview"`;
  - у `TransitionMap` з'явився рядок `("ManualReview", "approve") -> "Processing"`.
- `GeneratedPaymentRetryTests.cs`
  - у `ValidTransitionTests()` з'явився test-case для `Failed + send_to_review = ManualReview`;
  - у `ValidTransitionTests()` з'явився test-case для `ManualReview + approve = Processing`;
  - у `InvalidTransitionTests()` з'явився test-case для `ManualReview + retry`.

## Чому саме ці файли змінилися

Зміна в DSL є причиною зміни generated-коду:

1. Новий стан `ManualReview` сам по собі не створює логіку переходу.
2. Нові transitions у DSL створюють нові записи у `TransitionMap`.
3. Оскільки генератор тестів проходить по всіх `transitions`, для кожного нового transition автоматично з'явився valid test-case.
4. Оскільки у `invalidTransitions` додано `ManualReview + retry`, генератор додав invalid test-case.

Generated-файли руками не редагувалися: зміни отримані повторним запуском CLI над `payment_retry_fsm_v2.json`.
