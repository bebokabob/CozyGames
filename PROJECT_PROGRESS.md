# 📋 Прогресс и MVP статус — AutoShooter (Яндекс Игры / Unity 6)

**Путь проекта:** `C:\Users\marsi\UnityProkect\Shoot!\My project\`  
**Версия Unity:** `6000.6.0f1-x86_64` (URP, New Input System, WebGL)  
**Готовый билд для Яндекс Игр:** [AutoShooter_YandexGames.zip](file:///C:/Users/marsi/UnityProkect/Shoot!/My%20project/Builds/AutoShooter_YandexGames.zip) (`18.56 МБ`, WebGL Gzip, `v1.8.0`)

---

## ✅ Текущий статус (Обновление v1.8.0 — Акустический звук 44.1 kHz, полировка всех 5 карт и анти-пересвет)

- **Акустический процедурный звук ([AudioManager.cs](file:///C:/Users/marsi/UnityProkect/Shoot!/My%20project/Assets/Scripts/Core/AudioManager.cs)):**
  - Переписан на `44100 Hz` с IIR low-pass/high-pass фильтрацией, `SoftClip`-сатурацией, пулом на 12 голосов и анти-спам кулдаунами вместо сырых синусных писков.
  - Разные многовариантные звуки для **Автомата** (3 варианта), **Пулемёта** (`PlayMinigunShoot`), **Лазера** (FM + sub-разряд), **Ракетницы**, **Попаданий/Смерти врагов**, **Взрыва**, **Щита** (`PlayShieldHit`), **Магазина** (`PlayShopBuy`), **Переключения оружия** (`PlayWeaponSwitch`) и мягких аккордов **Бафа / Победы / Поражения**.
- **Аудит и полировка всех 5 локаций (скрины до/после + анти-пересвет):**
  - В [AutoShooter_ToonLit.shader](file:///C:/Users/marsi/UnityProkect/Shoot!/My%20project/Assets/Shaders/AutoShooter_ToonLit.shader) убран восковой спекуляр с матового окружения и добавлено мягкое сжатие пиковой яркости; в [SampleSceneProfile.asset](file:///C:/Users/marsi/UnityProkect/Shoot!/My%20project/Assets/Settings/SampleSceneProfile.asset) выставлен `Bloom.threshold = 1.15f`, `postExposure = 0`, снижен базовый солнечный/заполняющий свет.
  - **Город:** проверка просвета `IsClearOfVansAndLights` убрала наложение фонарей и клумб на припаркованные `Car_Van` и светофоры.
  - **Лес:** убраны квадратные серые плиты с тропы, перекрашены в тёмный замшелый гранит `Forest_Rock.fbx`, снят глянец с ёлок, расчищен диагональный обзор вокруг лесных избушек (`Forest_Cabin.fbx`) и сбалансированы грибы и камни на обеих сторонах.
  - **Трасса:** фонари расставлены по обеим обочинам, конусы собраны только вокруг фургонов, расширена и опущена под HUD арка `Highway_Arch.fbx`, круглые скалы заменены на ступенчатые месы `Highway_CanyonRock.fbx`.
  - **Пляж:** выровнена экспозиция `Coast_LifeguardTower.fbx` и добавлен настил под опоры, зонты с лежаками расставлены на обеих сторонах между пальмами, а в [AutoShooter_StylizedWater.shader](file:///C:/Users/marsi/UnityProkect/Shoot!/My%20project/Assets/Shaders/AutoShooter_StylizedWater.shader) сделан плавный анимированный прибой.
  - **Вулкан:** убраны жёлтые накладки на стыках моста (`Volcano_Spire.fbx` с базальтовым основанием вынесены в лавовое озеро), жаровни разведены с опорами арок и переведены в насыщенные оранжевые угли, смягчён `_HotColor` в [AutoShooter_ScrollingLava.shader](file:///C:/Users/marsi/UnityProkect/Shoot!/My%20project/Assets/Shaders/AutoShooter_ScrollingLava.shader).

### Обновление v1.7.0 (Тёплый свет, SkyDome, чистые зебры и хват оружия врагов)
- **Атмосферные шейдеры и свет (без «зловещей долины»):**
  - Обновлён [AutoShooter_ToonLit.shader](file:///C:/Users/marsi/UnityProkect/Shoot!/My%20project/Assets/Shaders/AutoShooter_ToonLit.shader) (`Custom/AutoShooter ToonLit`): мягкий S-образный Subsurface Wrap вместо резкой пластиковой тени, тёпло-холодное освещение полусферы (`Hemisphere Sky/Ground Bounce`), контактное приземление (`Ground AO`) и тонкая микро-фактура в мировом пространстве.
  - Добавлен [AutoShooter_SkyDome.shader](file:///C:/Users/marsi/UnityProkect/Shoot!/My%20project/Assets/Shaders/AutoShooter_SkyDome.shader) (`Custom/AutoShooter SkyDome`): купол неба с градиентом горизонта, тёплым солнцем и плывущими облаками под все 5 биомов.
  - Настроен тёплый солнечный `MainLight` + обратный заполняющий `FillLight`, а в [SampleSceneProfile.asset](file:///C:/Users/marsi/UnityProkect/Shoot!/My%20project/Assets/Settings/SampleSceneProfile.asset) переключён `TonemappingMode.Neutral`, сохранены `ColorAdjustments` (`AddObjectToAsset`) и смягчён `Bloom`/`Vignette`.
- **Чистые пешеходные переходы и парковка фургонов:** убраны продольные полосы разметки с пешеходных переходов (`BuildRoadDashes` пропускает зоны зебр и люки), а фургоны `Car_Van` припаркованы ровно наполовину на тротуаре / наполовину на дороге (`x = ±5.75`, крен `±2.5°` на бордюре).
- **Естественный хват оружия у врагов:** для вооружённых врагов (`Goblin_Full.fbx`, `Orc_Full.fbx`, `MiniBoss_Full.fbx`, `Boss_Full.fbx`) сформированы сжатые кулаки (`right_fist=True`), устранено скручивание правого предплечья/кисти в `Run_Smooth.fbx`, центры хвата рукоятей `Goblin_Weapon`, `Orc_Weapon`, `MiniBoss_Weapon` и `Boss_Weapon` выставлены в `(0,0,0)`, а `AttachGearToBone` крепит оружие строго в центр сжатого кулака кости `RightHand` с направлением клинков/молота вперёд-вверх.

### 1. Главный герой, отряд, анимации и 2-Bone IK (`HeroRigController`, `HeroAnimator.controller`)
- **Улучшенная 3D-модель `Hero_Full.fbx` (`15.7k` полигонов, Blender 5.1):** тактический шлем с центральным гребнем, задней вентиляцией, V-визором и антенной, усиленный ранец со светящимися энерго-ячейками на спине, перчатки-краги и набедренные щитки.
- **Выделенный контроллер `HeroAnimator.controller` + 4 боевые анимации (`Assets/Models/Animations/Hero/`):** `Hero_Idle.fbx` (широкая боевая стойка), `Hero_RunFwd.fbx`, `Hero_StrafeLeft.fbx`, `Hero_StrafeRight.fbx` через 1D `BlendTree` по `MoveX` и `MoveSpeed`.
- **Точный 2-Bone IK и привязка оружия (`HeroRigController.cs` + `PlayerController.cs`):**
  - Оружие крепится к груди/плечевому сокету (`WeaponSocket`), обе руки аналитически ставятся на рукоять и цевьё/переносную ручку под каждый из 4 видов оружия (винтовка/лазер у плеча, миниган от бедра с левой рукой сверху на ручке, ракетница на правом плече!).
  - Плавный `SmoothDamp` бега, наклон таза/торса в сторону движения, взгляд на ближайшего врага, отдача ствола вместе с кистями и живая микро-инерция бойцов отряда.
  - Позиция героя (`z = -3.7f`) и ракурс камеры (`(0, 11.4, -12.6)`) выставлены так, чтобы нижняя панель оружия не перекрывала ноги и ботинки героя.

### 1. Шейдеры (`Assets/Shaders/`), графика и 3D-модели (`Assets/Models/`, Blender 5.1)
- **5 кастомных URP 17 HLSL шейдеров (WebGL 2.0):**
  - `AutoShooter_ToonLit.shader` (`Custom/AutoShooter ToonLit`): стилизованный Toon-свет с мягким каскадным затенением, цветным Fresnel Rim-свечением, спекуляром и вспышкой попадания (`_HitFlash`) — применён к **153+ материалам** героев, врагов, оружия, бафов и окружения (`Assets/Materials/Toon/`).
  - `AutoShooter_LaserAdditive.shader` (`Custom/AutoShooter Laser`): аддитивный HDR-шейдер с пульсацией для лазера, вспышек и трассеров.
  - `AutoShooter_ScrollingLava.shader` (`Custom/AutoShooter Lava`): анимированная текучая лава с пульсирующими трещинами магмы в биоме «Вулкан».
  - `AutoShooter_StylizedWater.shader` (`Custom/AutoShooter Water`): анимированные волны, бирюзовые переливы и морская пена в биоме «Побережье».
  - `AutoShooter_EnergyShield.shader` (`Custom/AutoShooter EnergyShield`): 3D-купол энергетического щита вокруг героя (`ShieldDome`) при активации бафа `ЩИТ`.
- **Плавный скиннинг и анимация бега (`Run_Smooth.fbx`, 32 кадра @ 30 FPS):** исправлен резкий рывок старой анимации `Run_InPlace`, добавлено плавное смешивание весов коленей/бёдер/плеч/юбки камзола в `build_characters_v2.py` и синхронизация скорости аниматора `SetRunSpeed(...)`.
- **6 высокополигональных скелетных моделей (`11k–18k` полигонов)** с Humanoid-ригом Mixamo (`Run_Smooth` / `Idle` / `Death`):
  - `Hero_Full.fbx`, `Goblin_Full.fbx`, `Orc_Full.fbx`, `Golem_Full.fbx`, `MiniBoss_Full.fbx`, `Boss_Full.fbx`.
- **Оружие, отдача стволов и эффекты стрельбы (`LaserBeamVFX`, `HitEffect`, `Bullet`, `PlayerShooter`, `AudioManager`):**
  - `AssaultRifle.fbx` (**Автомат**): золотые трассеры (`34 м/с`, `2.4/с`), выброс латунных гильз, дульная звезда, сноп искр и отдача ствола.
  - `LaserRifle.fbx` (**Лазерная пушка**): корпус в стиле Fallout AER9; мгновенный длинный двухслойный красный луч `LaserBeamVFX` с белым ядром на всю дорогу (`pierce = 3`), прожигающие кольца, искры и отдача.
  - `MachineGun.fbx` (**Пулемёт**): 6-ствольный миниган с вибрацией-раскруткой при стрельбе (`7.2/с`), трассеры (`40 м/с`) с разбросом `±3.5°` и гильзы.
  - `RocketLauncher.fbx` (**Ракетница**): 3D-ракета с красной боеголовкой, стабилизаторами и реактивным соплом; обратный выхлоп (backblast), отдача и взрыв с ударной волной (`3.8 м`).
- **6 уникальных 3D-моделей бафов:** меч (`Buff_Sword.fbx`), молния (`Buff_Lightning.fbx`), фигурка стрелка (`Buff_ExtraShooter.fbx`), щит (`Buff_Shield.fbx`), подкова-магнит (`Buff_Magnet.fbx`), бомба (`Buff_Bomb.fbx`).
- **5 типов врагов (`Enemy_Goblin`, `Enemy_Orc`, `Enemy_Golem`, `Enemy_MiniBoss`, `Enemy_Boss`)** с `_HitFlash` вспышками при уроне и числовым HP-баром.
- **5 карт/биомов под 50 волн (`BiomeManager` + `WaveManager`, переключение каждые 10 волн):**
  1. `Biome_0_City` (волны 1–10): город с «зебрами» переходов, светофорами (`City_TrafficLight.fbx`), гидрантами (`City_Hydrant.fbx`), домами, клумбами, фонарями, фургонами и барьерами.
  2. `Biome_1_Forest` (волны 11–20): лесная тропа с камнями, мхом, соснами (`Forest_PineTree.fbx`), грибами (`Forest_Mushroom.fbx`), валунами (`Forest_Rock.fbx`) и хижинами (`Forest_Cabin.fbx`).
  3. `Biome_2_Highway` (волны 21–30): шоссе в каньоне с дорожными арками (`Highway_Arch.fbx`), конусами (`Highway_Cone.fbx`), скалами (`Highway_CanyonRock.fbx`) и закатным освещением.
  4. `Biome_3_Coast` (волны 31–40): деревянный пирс с золотым пляжем и бирюзовым океаном, пальмами (`Coast_PalmTree.fbx`), зонтиками (`Coast_Umbrella.fbx`) и спасательными вышками (`Coast_LifeguardTower.fbx`).
  5. `Biome_4_Volcano` (волны 41–50): обсидиановый мост с трещинами лавы, озерами раскалённой магмы, арками (`Volcano_Arch.fbx`), жаровнями (`Volcano_Brazier.fbx`) и пиками (`Volcano_Spire.fbx`).
- **Пост-процессинг и VFX:** URP `RenderScale 1.0`, `MSAA 4x`, `Soft Shadows 2048`, `Bloom + Neutral Tonemapping + ColorAdjustments + Vignette`, светящийся след пуль (`TrailRenderer`), вспышки/взрывы (`HitEffect` + `Resources/Mat_VFX.mat`).

### 2. Геймплей и UI
- Прямая стрельба по линии (`+Z`), исправленный мировой HP-бар (`EnemyHPBar.prefab` `210x40` при `0.0085` с `RectMask2D` и текстовым счётчиком `HPText`), всегда включённый у големов (`EnemyGolem`) и босса (`BossEnemy`), а также поднятые всплывающие цифры урона (`popupHeight = 2.6` / `3.3`).
- Кампания на 50 волн (`WaveManager.campaignMaxWaves = 50`) с баннерами смены локации (`НОВАЯ ЛОКАЦИЯ: ...!`), экраном победы **`ПОБЕДА! 50 ВОЛН!`** (`VictoryPanel`) и выбором **`БЕСКОНЕЧНЫЙ РЕЖИМ`** (`ВОЛНА ... ∞`) либо **`ЗАНОВО`**.
- Временная панель разработчика `[DEV]` (`DebugPanel`): переключение биома/волны (`1..50`), выдача монет (`+500`), активация бафов, триггер `Победа (50)`.
- Стреляемые и подбираемые бафы (`20 HP`) и левая панель магазина бафов (`BuffShop`): `УРОН x2`, `СКОРОСТЬ`, `+1 СТРЕЛОК` (до 5 бойцов в отряде), `ЩИТ`, `МАГНИТ`, `ВЗРЫВ`.
- Процедурный звук (`AudioManager`) + тряска камеры (`CameraShake` с `StopShake()` при паузе/смерти).
- Закруглённый 9-slice UI с глянцевыми кнопками, иконками сердечек, щита и монет.
- Рабочая кнопка **`ВОСКРЕСНУТЬ (РЕКЛАМА)`** (1 HP + Щит), меню **`ПАУЗА`** (звук, продолжить, заново) и экран **`ИГРА ОКОНЧЕНА`**.

### 3. Яндекс Игры SDK
- [YandexSDK.cs](file:///C:/Users/marsi/UnityProkect/Shoot!/My%20project/Assets/Scripts/Yandex/YandexSDK.cs), [YandexSDK.jslib](file:///C:/Users/marsi/UnityProkect/Shoot!/My%20project/Assets/Plugins/WebGL/YandexSDK.jslib) и [index.html](file:///C:/Users/marsi/UnityProkect/Shoot!/My%20project/Assets/WebGLTemplates/YandexGames/index.html) готовы (Interstitial при Game Over, Rewarded для воскрешения, пауза звука при рекламе, лидерборд `main`, безопасный фоллбэк на `127.0.0.1`).

---

## ⬜ Что можно добавить перед финальным релизом
- **Отключение/скрытие `[DEV]`-панели** перед загрузкой на продакшн в Яндекс Игры.
- **Магазин мета-прогрессии** за собранные монеты между забегами (прокачка базового урона, скорострельности, +1 сердце, стартовый напарник).
- **Ежедневные задания / таблица рекордов UI** через Яндекс Лидерборд.
