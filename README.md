# ColorLibs — библиотеки цветового ядра IKP

Репозиторий содержит четыре проекта цветовой платформы для .NET 10 и MAUI. Все проекты находятся в этой папке, а тестовое приложение подключает их из решения BaseLibsForClients.slnx.

## Состав

| Проект | Назначение |
|---|---|
| ColorCoreLib | Модели RGBA/HEX/HSV/HSL, контрастность, цветовые пространства, интерполяция, геометрия градиентов, эффекты, blending, гармонии и генераторы палитр |
| ColorAnalysisLib | Получение палитр из изображений, видео, аудио/FFT, YouTube, прямых URL, ресурсов Wallpaper Engine и произвольных байтов |
| ColorPicker.Maui | XAML-компоненты выбора цвета, RGB/A, многоцветных градиентов и цветовых гармоний |
| HardwareCapabilitiesLib | Обнаружение устройств, профили качества, параллельный CPU и настоящий Windows Direct3D 12 compute backend |

## Сборка

Из каталога решения:

dotnet restore .\BaseLibsForClients.slnx

Тестовое приложение Windows:
dotnet build .\TestMauiApp\TestMauiApp.csproj -f net10.0-windows10.0.19041.0

Библиотека пикера Android:
dotnet build ..\..\ThemeLibs\ColorLibs\ColorPicker.Maui\ColorPicker.Maui.csproj -f net10.0-android

Аппаратная библиотека без Windows API:
dotnet build ..\..\ThemeLibs\ColorLibs\HardwareCapabilitiesLib\HardwareCapabilitiesLib.csproj -f net10.0

Аппаратная библиотека Windows + ComputeSharp/D3D12:
dotnet build ..\..\ThemeLibs\ColorLibs\HardwareCapabilitiesLib\HardwareCapabilitiesLib.csproj -f net10.0-windows10.0.19041.0

## Цветовое ядро

- RGBA/HEX, RGB/HSV/HSL и WCAG-контрастность.
- sRGB, Linear RGB, HSL и OKLab интерполяция.
- Линейные, радиальные, конические, ромбические, отражённые и спиральные градиенты.
- Эффекты тона, насыщенности, vibrance, brightness, contrast, exposure, gamma, temperature, tint, sepia, grayscale, invert, posterize, threshold, colorize и RGB-матрица.
- Blend modes, цветовые гармонии и генерация случайных палитр с критериями.
- Комплементарные расширения: поворот HSL на 180°, RGB-инверсия, complementary gradient и triad.

## Анализ медиа

Изображения декодируются SkiaSharp и анализируются кластеризацией пикселей. Видео декодируется FFmpeg с выборкой кадров. Для аудио выполняется PCM-декодирование и FFT спектральных полос. YouTube/HTTP обрабатываются через YoutubeExplode/HttpClient.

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

ColorProcessingPipeline направляет пакет от 2048 цветов на GPU, если выбранный адаптер и эффект поддерживаются. Для маленьких массивов используется CPU, поскольку копирование памяти и dispatch на GPU может стоить дороже обработки. При потере устройства происходит fallback на параллельный CPU.

### Проверка GPU

В TestMauiApp есть кнопка «Проверить обработку на GPU». Она отправляет пакет цветов через общий pipeline и показывает выбранный backend, время и примеры результата.

В ходе проверки на DESKTOP-NTRK8TB был создан аппаратный провайдер NVIDIA GeForce RTX 2060 · Direct3D 12 / ComputeSharp. Сравнение CPU/GPU на 8192 случайных цветах и восьми наборах эффектов дало максимальное поканальное расхождение не более 0.000003.

## Интеграция

Тестовое приложение подключает все четыре проекта через ProjectReference и включено в BaseLibsForClients.slnx. ColorPicker.Maui использует ResourcesLib для получения цветов, стилей и изображений; приложение может переопределять семантические ключи в Application.Resources.
