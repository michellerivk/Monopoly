# Board visual assets

These assets are attached to the regular `Space.prefab`. `BoardSpaceVisualView` hides the layout on non-ownable spaces, colors each ownable stripe from its `PropertyDefinitionSO`, and keeps the owner marker hidden until a purchase occurs.

## Intended tile hierarchy

`Tile Visual Layout.prefab` is a child of the regular `Space.prefab`:

```
Space
  Tile Visual Layout
    Property Stripe       group color; always visible on ownable street tiles
    Owner Marker          hidden while unowned; player color after purchase
    House Anchor 1        first house
    House Anchor 2        second house
    House Anchor 3        third house
    House Anchor 4        fourth house
    Hotel Anchor          hotel replaces all four houses
```

The anchors use Y scale 5 to compensate for the existing Space prefab's Y scale of 0.2. Neutral-grey House and Hotel instances are already parented to the anchors and inactive by default.

## Prefabs

- `Property Stripe.prefab`: reusable thin group-color stripe.
- `Owner Marker.prefab`: reusable circular owner marker. It uses neutral Grey by default.
- `House.prefab`: neutral-grey stylized house.
- `Hotel.prefab`: larger neutral-grey stylized hotel.
- `Tile Visual Layout.prefab`: stripe, marker, and correctly spaced building anchors.

## Materials

The `Materials` folder contains all eight street-group stripe colors:

- Brown
- Light Blue
- Pink
- Orange
- Red
- Yellow
- Green
- Dark Blue

For owner markers, reuse the pawn materials so marker colors exactly match the players:

- `Assets/Models/Player Pieces/Red Player.mat`
- `Assets/Models/Player Pieces/Blue Player.mat`
- `Assets/Models/Player Pieces/Green Player.mat`
- `Assets/Models/Player Pieces/Yellow Player.mat`

The House and Hotel use `Assets/Materials/Grey.mat` by default. `Assets/Materials/Green.mat` and `Assets/Materials/Red.mat` are already available if you later want classic green houses and red hotels.

## Current runtime behavior

1. The stripe uses `PropertyDefinitionSO.PropertyColor`.
2. Non-ownable spaces hide the entire visual layout.
3. Unowned properties hide the owner marker.
4. A purchased property shows the marker in the owner's pawn color.

## Runtime behavior still to add

Development state does not exist yet. Once it does, activate zero to four House instances for levels 0-4, then hide all houses and activate the Hotel at hotel level.
