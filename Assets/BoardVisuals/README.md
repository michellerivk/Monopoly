# Board visual assets

These assets make up the 40 tiles of the board. They are placed inside `Assets/Prefabs/Space.prefab` and `Assets/Prefabs/CornerSpace Variant.prefab`, so a change here changes every tile.

## Tile hierarchy

```
Space
  Tile Faces              shows the one look that fits the space
    Street Face           colour band, name, price
    Priced Face           picture, name, price: railroads, companies and taxes
    Card Face             picture and name: Chance and Community Chest
    Corner Face           only in CornerSpace Variant, in place of the other three
  PawnAnchor
  Tile Visual Layout
    Owner Marker          hidden while unowned; player colour after purchase
    House Anchor 1 to 4   houses
    Hotel Anchor          a hotel replaces all four houses
```

`Tile Faces` cancels the stretched scale of the space, so everything below it has real sizes. The anchors use Y scale 5 for the same reason.

## What to edit

- **Look of all streets, cards or corners:** the face prefab in `Prefabs`.
- **Picture or background of one space:** `Tile Icon` and `Tile Color` in its asset below `Assets/Data`.
- **Colour of a street group:** `Property Color` in the assets of its streets. The windows use it too.
- **Shapes:** `Assets/Models/Board/Board Tiles.obj`. The bodies are 1.05 x 1.55, corners 1.55 x 1.55, so that neighbouring tiles touch.
- **Surfaces:** the materials whose name starts with `Tile`. `Tile Face`, `Tile Band`, `Tile Picture` and `Tile Owner Marker` get their final colour or picture when the board starts.

## Behaviour

1. `BoardSpaceFaceView` picks the look by the kind of space, and `BoardTileFace` fills in its texts, colours and picture.
2. `BoardSpaceVisualView` shows the owner and the buildings. Spaces that nobody can own hide this part.
3. A mortgaged property shows a red tag in place of its price.
4. The house and hotel use `Property Dark Green` and `Property Bordo`.
