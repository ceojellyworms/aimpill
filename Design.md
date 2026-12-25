# Изменения интерфейса и графики

## Задача

Быстро настраивать тренировку, сохраняя исходные параметры чувствительности. Для меню сохранены графитовые панели и бирюзовое выделение. В центре внимания — выбранная локация и вид оружия из тира. Прицел использует один и тот же код в игре и в уменьшенном предпросмотре.

## Изменения

- В настройках тира кнопки объединены в ряды с одинаковой высотой, между группами оставлены увеличенные отступы.
- Выбор режима отмечен приглушённым фоном. Самое яркое выделение у основного действия.
- Для числовых полей использованы одинаковые кнопки изменения значения. Сохранена метка прицела в навигации.
- В подсказках отражены новые цели и назначение Esc. В параметрах сохранён обычный регистр.
- Для текста и чисел сохранены Segoe UI и Segoe UI Semibold.
- Прежние три вкладки остались на своих местах. Четвёртая открывает настройку тира и прицела с предпросмотром.
- В главном окне Tab и Shift+Tab перемещают рамку фокуса, Enter выбирает действие.
- Оружие, прицел, модель шара и площадка отрисовываются движком. Дальний план использует иллюстрации. Персонажи собраны из двухмерных спрайтов с подвижными ногами.
- Анимация смены оружия, осмотра, отдачи и шага привязана ко времени сеанса. На паузе таймер останавливается.

## Иллюстрации

Ниже приведены запросы к imagegen. Общее описание для файлов 0.png–4.png соединено с соответствующим описанием локации и заключительной частью.

> Widescreen 16:9 horizontal video game environment matte painting for a first person aim practice game, a gorgeous hand painted high production anime movie background with strong atmospheric depth, crisp stylized details and cinematic natural light.

- `0.png` — Kyoto hillside at golden pink dusk. Traditional tiled rooftops, multi-tiered high Japanese vermilion pagoda on the right, a shrine on the left softly lit with lanterns, distant modern city and lavender Mt Fuji with coral clouds. Pink cherry blossom branches framing the upper corners.
- `1.png` — Bangkok seen from across the Chao Phraya river at blue hour, monumental golden seated Buddha on right in ornate Thai temple compound, a broad living city with many elegant glass skyscrapers, lit windows, riverboats and shimmering warm reflections in indigo water.
- `2.png` — A secluded high alpine mountain lake, staggering towering snowy jagged peaks in morning sun, mist between fir forests, teal glacial lake with solitary cozy wood chalet on the left shore, wilderness, pastel clouds and an eagle.
- `3.png` — Tropical seaside looking out on a stunning turquoise bay, palm fronds on both outer sides, white sandy beach in lower quarter and white foam, distant rocky islands and one tiny white yacht, sunlit high fluffy clouds, midday ultramarine blue sky.
- `4.png` — Los Angeles, a vista from the Hollywood hills over downtown LA skyscrapers at a vivid apricot California sunset, layer upon layer of hills and art deco houses, silhouettes of very tall thin iconic fan palms on both sides, a pink sky, golden light glinting off towers, violet shadows.

> Composition IMPORTANT: horizon at 51% height, wide level camera, sky top 40%, iconic landmarks framed in middle 65% of width, leave image center relatively low contrast for later gameplay. This image IS the distant scenery. No objects close to viewer, no foreground flooring, no terrace, no balcony, no ground platform, no HUD, no words, no overlays, no crosshair, no people, no guns, no borders. One edge-to-edge scene.

Для actors.png использован прозрачный фон.

> Create ONE transparent PNG game sprite atlas, square. Two separate original full-body adult female anime action game operatives in matching clean crisp cel shading, facing viewer, symmetrical relaxed alert standing A-pose, both boots fully visible, front orthographic. One centered precisely in left half and second in right half. Identical scale, height 94% of canvas, natural athletic proportions 6 heads tall. Left woman short chin length white hair bob, small coral radio earcups, bright teal eyes, dark navy utility suit, coral cropped armored jacket over fully covered torso, cargo pants with light panels, black combat boots. Right woman short dark purple pixie hair with red hairclip, amber eyes, scarlet high collared techwear coat to hips over black fitted full body suit and straps, shin guards and red shoes. Expressive detailed anime faces, graphic bold silhouettes, black outline and thin cream rim light. No weapons, no props, no background, no shadows, no labels, no text, no glow, no VFX. Nothing touching canvas edges or the other half.

В работе использованы рекомендации [unslop](https://heydamir.design/unslop) Дамира Соколовского ([@heydamir](https://x.com/heydamir), CC BY 4.0) и ECC по анимации и тестированию C#.
