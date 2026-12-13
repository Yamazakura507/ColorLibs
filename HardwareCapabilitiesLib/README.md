# HardwareCapabilitiesLib

Сервис собирает доступные системные характеристики, число логических CPU, оценку доступной памяти и перечень дисплейных адаптеров Windows. По ним выдаётся рекомендуемый профиль качества и лимит изображения.

## Вычислительные backend

- Для обычного `net10.0` используется параллельный CPU pipeline.
- Для `net10.0-windows10.0.19041.0` `HardwareCapabilitiesService.CreateDefaultAccelerators()` автоматически пытается создать аппаратный Direct3D 12 compute backend на базе ComputeSharp.
- На Android и других target frameworks, для которых Windows backend не включается, используется CPU fallback.
- `ColorProcessingPipeline` направляет совместимые пакеты от 2048 цветов на аппаратный backend; маленькие пакеты обрабатываются CPU, поскольку стоимость передачи данных и dispatch может оказаться выше вычислений.
- При отказе/потере GPU-устройства операция повторяется на CPU.

Обнаружение дисплейного адаптера не тождественно доступности вычислений: `GpuDetected` и `GpuComputeAvailable` в отчёте имеют разный смысл. WARP/software fallback не считается аппаратным ускорением.

## Владение ресурсами

`DirectX12GpuColorAccelerator` владеет нативным `GraphicsDevice` и реализует `IDisposable`. Если `HardwareCapabilitiesService` создаёт встроенные accelerator-объекты самостоятельно, он освобождает их при `Dispose()`. Accelerator, переданные вызывающим кодом в конструктор, по умолчанию остаются собственностью вызывающего кода; передача владения возможна явно через `ownsAccelerators: true`. `ColorProcessingPipeline` освобождает только созданный им сервис. Переданные в pipeline сервисы и accelerator-объекты остаются собственностью вызывающего кода.

Рекомендуемый шаблон:

```csharp
using var pipeline = new ColorProcessingPipeline();
ColorRgba[] result = await pipeline.ApplyAsync(colors, settings, cancellationToken);
```

`RecommendedParallelism` возвращает дешёвый лимит CPU-параллелизма и не запускает повторное обнаружение GPU/дисплейных адаптеров. Полный `HardwareCapabilitiesReport` собирается отдельно по запросу.
