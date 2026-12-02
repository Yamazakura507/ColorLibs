# ColorLibs — библиотеки цветового ядра IKP

Репозиторий содержит четыре production-библиотеки цветовой платформы для .NET 10 и MAUI. Проекты входят в решение `BaseLibsForClients.slnx`.

## Состав

| Проект | Назначение |
|---|---|
| ColorCoreLib | Модели RGBA/HEX/HSV/HSL, контрастность, цветовые пространства, интерполяция, геометрия градиентов, эффекты, blending, гармонии и генераторы палитр |
| ColorAnalysisLib | Получение палитр из изображений, видео, аудио/FFT, YouTube, прямых URL, ресурсов Wallpaper Engine и произвольных байтов |
| ColorPicker.Maui | XAML-компоненты выбора цвета, RGB/A, многоцветных градиентов и цветовых гармоний |
| HardwareCapabilitiesLib | Обнаружение устройств, профили качества, параллельный CPU и настоящий Windows Direct3D 12 compute backend |

## Сборка

Из каталога решения:

```powershell
dotnet restore .\BaseLibsForClients.slnx

dotnet build ..\..\ThemeLibs\ColorLibs\ColorPicker.Maui\ColorPicker.Maui.csproj -f net10.0-android
dotnet build ..\..\ThemeLibs\ColorLibs\ColorPicker.Maui\ColorPicker.Maui.csproj -f net10.0-windows10.0.19041.0

dotnet build ..\..\ThemeLibs\ColorLibs\ColorAnalysisLib\ColorAnalysisLib.csproj -f net10.0
dotnet build ..\..\ThemeLibs\ColorLibs\ColorAnalysisLib\ColorAnalysisLib.csproj -f net10.0-windows10.0.19041.0

dotnet build ..\..\ThemeLibs\ColorLibs\HardwareCapabilitiesLib\HardwareCapabilitiesLib.csproj -f net10.0
dotnet build ..\..\ThemeLibs\ColorLibs\HardwareCapabilitiesLib\HardwareCapabilitiesLib.csproj -f net10.0-windows10.0.19041.0
```

## Цветовое ядро

- RGBA/HEX, RGB/HSV/HSL и WCAG-контрастность.
- sRGB, Linear RGB, HSL и OKLab интерполяция.
- Линейные, радиальные, конические, ромбические, отражённые и спиральные градиенты.
- Эффекты тона, насыщенности, vibrance, brightness, contrast, exposure, gamma, temperature, tint, sepia, grayscale, invert, posterize, threshold, colorize и RGB-матрица.
- Blend modes, цветовые гармонии и генерация случайных палитр с критериями.
- Комплементарные расширения: поворот HSL на 180°, RGB-инверсия, complementary gradient и triad.

### Контракт градиентов

`ColorGradient.Normalize()` создаёт нормализованную копию: сортирует stop по offset, ограничивает offset диапазоном 0–1, добавляет отсутствующие крайние stop, ограничивает координаты центра и гарантирует положительный Radius.

Пустой список stop превращается в чёрно-белый градиент. Одиночный stop сохраняет offset и цвет; если он находится внутри диапазона, к нему добавляются крайние stop с тем же цветом (три точки в результате). Несколько stop получают недостающие края цветом ближайшей крайней точки. Повторную нормализацию нужно выполнять на границе импорта/изменения модели, не в цикле рендеринга.

## Анализ медиа

Изображения декодируются SkiaSharp и анализируются кластеризацией пикселей. Видео декодируется FFmpeg с выборкой кадров. Для аудио выполняется PCM-декодирование и FFT спектральных полос; окно Hann вычисляется один раз на тип FFT-размера, а рабочий FFT-буфер переиспользуется между кадрами.

Сетевая загрузка выделена в `RemoteMediaDownloader`; загрузчик проверяет схемы URL и HTTPS downgrade при redirect, учитывает Content-Length и считает фактически полученные байты во время копирования. Максимальный размер и временные файлы управляются в отдельном сервисе. `SavedGradientCollection` независимо от MAUI-визуализации управляет FIFO-сохранением, дедупликацией, импортом и приведением stop. Максимальный размер удалённого медиа — 512 MiB. Временный файл удаляется при завершении анализа или при ошибке. Если `ColorAnalyzer` создал `HttpClient`, он освобождается через `Dispose()`; переданный вызывающим кодом клиент остаётся владельцу.

YouTube URL передаются специализированному анализатору YoutubeExplode; обработка прямых HTTP(S) URL осуществляется отдельным загрузчиком.

### Внешние требования

FFmpeg нужен для видео и аудио, а также для объединения отдельных адаптивных потоков YouTube. В Windows установите актуальную сборку FFmpeg, добавьте папку с ffmpeg.exe в PATH либо задайте FFMPEG_PATH. Для Android desktop ffmpeg.exe не подходит: требуется Android-совместимый бинарник и отдельный адаптер/упаковка.

Wallpaper Engine:
- Экспортированные изображения и видео анализируются обычными методами.
- На Windows возможно семплирование видимого виртуального рабочего стола при активном Wallpaper Engine. Окна и иконки могут попасть в снимок.
- scene.pkg и внутренние веб-/сценовые данные Wallpaper Engine пока не декодируются как самостоятельные проектные форматы.

Анализ произвольных байтов — статистическое преобразование каналов/энтропии, а не семантическое распознавание содержимого.

## Аппаратное ускорение

Windows backend собран на ComputeSharp и Direct3D 12. Пакет ComputeSharp добавляется только для Windows target; обычный net10.0 и мобильные проекты не ссылаются на Windows-графический стек.

Проверки разделены:
- GpuDetected — дисплейный адаптер найден системным API.
- GpuComputeAvailable — создан и доступен настоящий аппаратный compute provider.
- WARP/software fallback диагностируется отдельно и никогда не считается GPU-ускорением.

На Windows провайдер перебирает устройства Direct3D 12 и выбирает только те, которые сообщают IsHardwareAccelerated. Наличие установленного DirectX само по себе не гарантирует поддержку D3D12 compute: нужны совместимый GPU, поддержка драйвером Direct3D 12 и доступный compute pipeline.

Если адаптер найден, а compute backend не создаётся, тестовое приложение предлагает открыть официальный сайт драйвера:
- NVIDIA: https://www.nvidia.com/Download/index.aspx
- AMD: https://www.amd.com/en/support/download/drivers.html
- Intel: https://www.intel.com/content/www/us/en/download-center/home.html

Переход выполняется после подтверждения пользователя. Приложение не пытается тихо устанавливать драйвер или запускать установку с повышенными привилегиями. Windows DirectX runtime поставляется с Windows; отдельные CUDA/OpenCL SDK для встроенного Direct3D 12 backend не нужны. ComputeSharp поставляется через NuGet и компилирует шейдеры в приложении.

ColorProcessingPipeline направляет пакет от 2048 цветов на GPU, если выбранный адаптер и эффект поддерживаются. Для маленьких массивов используется CPU, поскольку копирование памяти и dispatch на GPU может стоить дороже обработки. При потере устройства происходит fallback на параллельный CPU. Полный HardwareCapabilitiesReport собирается отдельно; определение CPU parallelism не вызывает повторное перечисление display adapters.

`ColorProcessingPipeline` освобождает собственный HardwareCapabilitiesService и GPU provider при Dispose, если создал их сам. Сервисы и accelerator, переданные извне, остаются собственностью вызывающего кода.

## Производительность ColorPicker.Maui

Изменение цвета и градиента обрабатывается через source-aware transaction в `ColorPickerView`; исходный контрол не записывает своё значение обратно самому себе. Preview обновляется одноразовым 16,7-мс dispatcher timer. При изменении stop-коллекцией управляет `GradientStopEditor`, а не визуальная панель.

- `GradientStopDrawable`: 240 семплов строятся при изменении модели и хранятся в `LinearGradientPaint`; Draw выполняет один fill вместо 240 `FillRectangle`.
- `PickerPreviewDrawable`: 200 семплов хранятся в кэшированном `LinearGradientPaint`; Draw выполняет один fill вместо 200 прямоугольников. Solid preview остаётся одноцветной заливкой.
- `GeometryDrawable`: 64×36 цветовых семплов строятся при изменении модели и группируются в 36 горизонтальных cached paints; Draw выполняет 36 заливок вместо 2304 отдельных прямоугольников.
- Альфа-шахматка построена из двух кэшированных PathF, а не 40 отдельных прямоугольников.

## Интеграция

Потребитель подключает необходимые библиотеки через `ProjectReference` или NuGet. `ColorPicker.Maui` использует `ResourcesLib` для получения цветов, стилей и изображений; приложение может переопределять семантические ключи в `Application.Resources`.
