# Скины героя в комиксах

Панели комиксов нарисованы в одном скине героя (`Painted Skin`, сейчас Shipboy). Для каждого другого скина хранится только **патч**: прямоугольник вокруг героя, перерисованный в новом скине. При показе комикса `UIComicCutscene` спрашивает выбранный скин игрока, `ComicSkinSet` решает, разрешён ли он в этом комиксе, и `ComicHeroSlot` кладёт патчи поверх арта панелей.

## Где что лежит

| Что | Где |
|---|---|
| Префабы комиксов (грузятся по требованию) | `Assets/_PirateIsland/Comics/Resources/Comics/` |
| Панели | `Assets/_PirateIsland/Comics/<Комикс>/Panels/` |
| Патчи скинов | `Assets/_PirateIsland/Comics/<Комикс>/Skins/<Скин>/` |
| Референсы скинов для Codex | `Tools/ComicSkins/Refs/<Скин>/` (`turnaround.png`, `closeup.png`, `description.md`) |
| Рабочие папки задач (в git не идут) | `Tools/ComicSkins/Work/<Комикс>/<Скин>/` |

## Окно `Tools → Comics → Comic Skins`

- **Player Skins** — рендер референса модели (`Render Reference`) и статус описания.
- По каждому комиксу:
  - `Painted Skin` — какой скин нарисован на панелях;
  - галочка над колонкой скина — разрешён ли он в этом комиксе;
  - колонка `Hero` — на каких панелях виден герой;
  - в ячейках статус патча.
- Меню `Actions` у колонки скина: `Export Job`, `Import Patches`, `Render Book Preview`, `Preview in Prefab Mode`, `Remove Patches`.
- Внизу список проблем. Тот же валидатор запускается из `Tools → Comics → Validate Comics` и перед сборкой. Сломанная ссылка триггера на комикс валит сборку.

## Добавить скин в комикс

1. Один раз на скин: `Render Reference`, затем написать `Refs/<Скин>/description.md` — как скин выглядит словами. Это главный текст для Codex.
2. В окне отметить скин в нужных комиксах и проверить колонку `Hero`.
3. `Actions → Export Job`. Появится `Work/<Комикс>/<Скин>/job.json`.
4. Подготовить кадры и запустить Codex (Python 3 с numpy и Pillow):

   ```
   python Tools/ComicSkins/comic_skins.py prepare "Tools/ComicSkins/Work/Iron Mine Comic/Pirate C"
   python Tools/ComicSkins/comic_skins.py draw    "Tools/ComicSkins/Work/Iron Mine Comic/Pirate C" --parallel 3
   python Tools/ComicSkins/comic_skins.py composite "Tools/ComicSkins/Work/Iron Mine Comic/Pirate C"
   ```

   - `draw` пропускает уже нарисованные панели, поэтому его можно перезапускать.
   - `--only i03` перерисовывает одну панель (вместе с `--force`).
   - `--anchor <png>` передаёт одобренную панель как образец стиля.
5. Открыть `review.png` в папке задачи. В каждой строке три кадра: оригинал | склейка с рамкой патча | выход Codex с областью героя.
   - Если маска захватила лишнее или не всё, задать область героя вручную в `rois.json` (`{"i03_a_boat_will_do": [x, y, w, h]}`, пиксели панели) и повторить `composite`.
6. `Actions → Import Patches`, затем `Render Book Preview` для финальной проверки.

## Как устроен патч

- Codex перерисовывает весь кадр. `composite` выравнивает его с оригиналом и строит маску отличий внутри области героя. Codex сообщает эту область сам, либо она берётся из `rois.json`.
- Затем склейка по маске с мягким краем. Патч — непрозрачный прямоугольник, выровненный по сетке 4 px, и его внешняя рамка — пиксели оригинала. Поэтому на Android (ETC2) сжатые блоки на краю совпадают с панелью, и шва нет.
- Импорт панелей и патчей задаёт `ComicArtPostprocessor`: спрайт, без мипов, Android ETC2 RGB. Размеры панелей должны быть кратны 4.
