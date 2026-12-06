"""Generates blocktypes, itemtypes, lang and modinfo for These Old Bones.
Run: python3 tools/gen_json.py  (from the repo root)"""
import json, os

BASE = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'resources')
ROOT = os.path.join(BASE, 'assets', 'theseoldbones')
VERSION = '1.1.0'

def W(rel, obj):
    p = os.path.join(ROOT, rel); os.makedirs(os.path.dirname(p), exist_ok=True)
    json.dump(obj, open(p, 'w'), indent=1)

CREATIVE = {"general": ["*"], "almostmods": ["*"]}
SED = ["andesite", "chalk", "chert", "conglomerate", "limestone", "claystone", "granite", "sandstone", "shale", "basalt", "peridotite", "phyllite", "slate", "bauxite"]
ROCK_SOUNDS = {"walk": "game:walk/stone", "byTool": {"Pickaxe": {"hit": "game:block/rock-hit-pickaxe", "break": "game:block/rock-break-pickaxe"}}}
CERAMIC_SOUNDS = {"walk": "game:walk/stone", "break": "game:block/ceramicbreak", "hit": "game:block/ceramichit", "place": "game:block/ceramicplace"}
def T(x=0, y=0, z=0): return {"x": x, "y": y, "z": z}

# ---------------------------------------------------------------- fossil bone blocks (buried skeletons)
W('blocktypes/fossilbone.json', {
    "code": "fossilbone",
    "class": "TobFossilBone",
    "entityClass": "TobFossilBone",
    "variantgroups": [{"code": "rock", "states": SED}],
    "creativeinventory": CREATIVE,
    "shape": {"base": "game:block/basic/cube"},
    "textures": {"all": {"base": "game:block/stone/rock/{rock}1"}, "rock": {"base": "game:block/stone/rock/{rock}1"},
                 "bone": {"base": "theseoldbones:block/fossilbone"}, "amber": {"base": "theseoldbones:block/amber"}},
    "attributes": {"handbook": {"groupBy": ["fossilbone-*"]}},
    "blockmaterial": "Stone",
    "replaceable": 90, "resistance": 6, "requiredMiningTier": 2, "lightAbsorption": 1, "maxStackSize": 4,
    "sidesolid": {"all": False}, "sideopaque": {"all": False},
    "sounds": ROCK_SOUNDS,
    "heldTpIdleAnimation": "holdbothhandslarge", "heldTpUseAnimation": "twohandplaceblock",
    "tpHandTransform": {"translation": T(-1.2, -1.1, -0.8), "rotation": T(-2, 25, -78), "scale": 0.37},
})

# ---------------------------------------------------------------- skeleton mount (display)
W('blocktypes/skeletonmount.json', {
    "code": "skeletonmount",
    "class": "TobSkeletonMount",
    "entityClass": "TobSkeletonMount",
    "behaviors": [{"name": "HorizontalOrientable", "properties": {"dropBlockFace": "north"}}],
    "variantgroups": [{"code": "side", "loadFromProperties": "abstract/horizontalorientation"}],
    "creativeinventory": {"general": ["*-north"], "almostmods": ["*-north"]},
    "shape": {"base": "theseoldbones:block/skeletonmount", "rotateYByType": {"*-north": 0, "*-east": 270, "*-south": 180, "*-west": 90}},
    "textures": {"plinth": {"base": "game:block/stone/polishedrock/granite"}, "wood": {"base": "game:block/wood/debarked/oak"},
                 "bone": {"base": "theseoldbones:block/fossilbone"}, "firedclay": {"base": "game:block/clay/hardened/earthyorange"},
                 "rawclay": {"base": "game:block/clay/redclay"}},
    "blockmaterial": "Stone",
    "replaceable": 500, "resistance": 2, "lightAbsorption": 0, "maxStackSize": 1,
    "sidesolid": {"all": False}, "sideopaque": {"all": False}, "emitsideao": {"all": False},
    "collisionbox": {"x1": 0, "y1": 0, "z1": 0, "x2": 1, "y2": 0.25, "z2": 1},
    "selectionbox": {"x1": 0, "y1": 0, "z1": 0, "x2": 1, "y2": 0.25, "z2": 1},
    "sounds": {"walk": "game:walk/stone", "place": "game:block/rock-hit-pickaxe", "break": "game:block/rock-break-pickaxe", "hit": "game:block/rock-hit-pickaxe"},
    "guiTransform": {"origin": T(0.5, 0.1, 0.5), "scale": 1.2},
})

# ---------------------------------------------------------------- geode
W('blocktypes/geode.json', {
    "code": "geode",
    "class": "TobGeode",
    "variantgroups": [{"code": "rock", "states": SED}],
    "creativeinventory": CREATIVE,
    "shape": {"base": "theseoldbones:block/geode"},
    "textures": {"rock": {"base": "game:block/stone/rock/{rock}1", "overlays": ["theseoldbones:block/geode-overlay"]}},
    "attributes": {"handbook": {"groupBy": ["geode-*"]}},
    "blockmaterial": "Stone",
    "replaceable": 500, "resistance": 1, "lightAbsorption": 0, "maxStackSize": 16,
    "sidesolid": {"all": False}, "sideopaque": {"all": False}, "emitsideao": {"all": False},
    "collisionbox": {"x1": 0.1875, "y1": 0, "z1": 0.1875, "x2": 0.8125, "y2": 0.5, "z2": 0.8125},
    "selectionbox": {"x1": 0.1875, "y1": 0, "z1": 0.1875, "x2": 0.8125, "y2": 0.5, "z2": 0.8125},
    "sounds": {"walk": "game:walk/stone", "place": "game:block/rock-hit-pickaxe", "break": "game:block/rock-break-pickaxe", "hit": "game:block/rock-hit-pickaxe"},
    "guiTransform": {"origin": T(0.5, 0.25, 0.5), "scale": 1.9},
    "groundTransform": {"origin": T(0.5, 0, 0.5), "scale": 3},
    "tpHandTransform": {"translation": T(-0.9, -0.4, -0.6), "scale": 0.7},
})

# ---------------------------------------------------------------- ancient pot (worldgen loot)
W('blocktypes/ancientpot.json', {
    "code": "ancientpot",
    "class": "TobAncientPot",
    "creativeinventory": CREATIVE,
    "shape": {"base": "theseoldbones:block/ancientpot"},
    "textures": {"clay": {"base": "theseoldbones:block/ancientpot"}, "inside": {"base": "theseoldbones:block/ancientpot-inside"}},
    "blockmaterial": "Ceramic",
    "replaceable": 500, "resistance": 0.8, "lightAbsorption": 0, "maxStackSize": 4,
    "sidesolid": {"all": False}, "sideopaque": {"all": False}, "emitsideao": {"all": False},
    "collisionbox": {"x1": 0.125, "y1": 0, "z1": 0.125, "x2": 0.875, "y2": 0.75, "z2": 0.875},
    "selectionbox": {"x1": 0.125, "y1": 0, "z1": 0.125, "x2": 0.875, "y2": 0.75, "z2": 0.875},
    "sounds": CERAMIC_SOUNDS,
    "guiTransform": {"origin": T(0.5, 0.35, 0.5), "scale": 1.2},
})

# ---------------------------------------------------------------- fossils (items)
BONES = ["tooth", "claw"]
IMPRINTS = ["shell", "ammonite", "leaf", "fern", "feather", "trilobite", "fish", "beetle"]
shapeByType = {"*-" + b: {"base": "theseoldbones:item/fossil/" + b} for b in BONES}
shapeByType["*"] = {"base": "theseoldbones:item/fossil/plate"}
texturesByType = {"*-" + b: {"bone": {"base": "theseoldbones:block/fossilbone"}, "dark": {"base": "theseoldbones:item/fossil/stone"}} for b in BONES}
texturesByType["*"] = {"fossil": {"base": "theseoldbones:item/fossil/{type}"}, "stone": {"base": "theseoldbones:item/fossil/stone"}}
W('itemtypes/fossil.json', {
    "code": "fossil",
    "class": "TobFossil",
    "variantgroups": [{"code": "type", "states": BONES + IMPRINTS}],
    "behaviors": [{"name": "GroundStorable", "properties": {"layout": "Quadrants", "collisionBox": {"x1": 0, "y1": 0, "z1": 0, "x2": 1, "y2": 0.125, "z2": 1}}}],
    "shapeByType": shapeByType,
    "texturesByType": texturesByType,
    "creativeinventory": CREATIVE,
    "maxstacksize": 16,
    "materialDensity": 1800,
    "attributes": {
        "displaycaseable": True, "shelvable": True,
        "displayable": {"shelf": {"size": {"width": 6, "height": 3, "length": 6}}},
        "onDisplayTransform": {"origin": T(0.5, 0, 0.5), "scale": 0.9},
        "onshelfTransform": {"origin": T(0.5, 0, 0.5), "scale": 0.8},
        "groundStorageTransform": {"origin": T(0.5, 0, 0.5), "scale": 0.9},
        "handbook": {"groupBy": ["fossil-*"]},
        "prospectsByType": {"*-tooth": True, "*-claw": True, "*-shell": True, "*": False},
    },
    "guiTransform": {"rotation": T(-30, 45, 0), "origin": T(0.5, 0.15, 0.5), "scale": 1.9},
    "groundTransform": {"origin": T(0.5, 0, 0.5), "scale": 2.6},
    "tpHandTransform": {"translation": T(-0.8, -0.3, -0.6), "rotation": T(0, 0, -40), "scale": 0.6},
    "fpHandTransform": {"rotation": T(30, 20, 0), "scale": 1.4},
})

# ---------------------------------------------------------------- schematics
W('itemtypes/potteryschematic.json', {
    "code": "potteryschematic",
    "class": "TobSchematic",
    "variantgroups": [{"code": "type", "states": ["amphora", "urn", "vase"]}],
    "shape": {"base": "theseoldbones:item/schematic"},
    "textures": {"paper": {"base": "theseoldbones:item/schematic-{type}"}, "cord": {"base": "theseoldbones:item/schematic-cord"}},
    "creativeinventory": CREATIVE,
    "maxstacksize": 1,
    "attributes": {"displaycaseable": True, "shelvable": True, "handbook": {"groupBy": ["potteryschematic-*"]}},
    "guiTransform": {"rotation": T(-40, 30, 0), "origin": T(0.5, 0.1, 0.5), "scale": 1.6},
    "groundTransform": {"origin": T(0.5, 0, 0.5), "scale": 2.5},
    "tpHandTransform": {"translation": T(-0.8, -0.3, -0.6), "scale": 0.6},
})

# ---------------------------------------------------------------- ancient crops, seeds, grain
CROPS = [  # type, thriveMin, thriveMax, coldDamageBelow, heatDamageAbove, nutrient
    ("frigid", -10, 4, -30, 22, "K"),
    ("cold", 0, 10, -20, 28, "P"),
    ("cool", 6, 16, -12, 32, "N"),
    ("temperate", 12, 22, -6, 36, "K"),
    ("warm", 18, 30, 0, 42, "P"),
    ("hot", 26, 40, 8, 50, "N"),
]
TYPES = [c[0] for c in CROPS]
STAGES = 7
W('blocktypes/crop.json', {
    "code": "crop",
    "class": "BlockCrop",
    "behaviors": [{"name": "Unstable"}],
    "variantgroups": [{"code": "type", "states": TYPES}, {"code": "stage", "states": [str(i) for i in range(1, STAGES + 1)]}],
    "creativeinventory": {"general": [""]},
    "renderpass": "OpaqueNoCull",
    "shape": {"base": "game:block/plant/crop/default*"},
    "blockmaterial": "Plant",
    "textures": {"crop": {"base": "theseoldbones:block/crop/{type}/normal{stage}"}},
    "attributesByType": {
        "crop-%s-*" % t: {"thriveMin": mn, "thriveMax": mx, "sitHeight": 0.55, "tickGrowthProbability": 0.05, "foodTags": ["nibbleCrop"], "handbook": {"include": True}}
        for (t, mn, mx, cd, hd, nu) in CROPS
    },
    "sideopaque": {"all": False}, "sidesolid": {"all": False},
    "replaceable": 3000, "lightAbsorption": 0, "resistance": 0.5,
    "sounds": {"place": "game:block/plant", "break": "game:block/plant", "hit": "game:block/plant"},
    "rainPermeable": False,
    "dropsByType": {
        "*-%d" % STAGES: [
            {"type": "item", "code": "theseoldbones:ancientseeds-{type}", "quantity": {"avg": 1.3}},
            {"type": "item", "code": "theseoldbones:ancientgrain-{type}", "quantity": {"avg": 3, "var": 0.5}},
        ],
        "*": [{"type": "item", "code": "theseoldbones:ancientseeds-{type}", "quantity": {"avg": 0.7}}],
    },
    "cropPropsByType": {
        "crop-%s-*" % t: {"requiredNutrient": nu, "nutrientConsumption": 35, "growthStages": STAGES, "totalGrowthMonths": 1.6,
                          "coldDamageBelow": cd, "heatDamageAbove": hd}
        for (t, mn, mx, cd, hd, nu) in CROPS
    },
    "collisionbox": None,
    "selectionbox": {"x1": 0.0625, "y1": 0, "z1": 0.0625, "x2": 0.9375, "y2": 0.4, "z2": 0.9375},
    "materialDensity": 200,
    "combustibleProps": {"burnTemperature": 600, "burnDuration": 10},
    "frostable": True,
})
W('itemtypes/ancientseeds.json', {
    "code": "ancientseeds",
    "class": "TobAncientSeed",
    "behaviors": [{"name": "GroundStorable", "properties": {"layout": "Quadrants", "ctrlKey": True,
                   "selectionBox": {"x1": 0, "y1": 0, "z1": 0, "x2": 1, "y2": 0.1, "z2": 1},
                   "collisionBox": {"x1": 0, "y1": 0, "z1": 0, "x2": 0, "y2": 0, "z2": 0}, "scale": 0.5}}],
    "variantgroups": [{"code": "type", "states": TYPES}],
    "shape": {"base": "game:item/resource/seeds/seedbag"},
    "textures": {"seed": {"base": "theseoldbones:item/ancientseeds-{type}"}},
    "attributes": {"groundStorageTransform": {"translation": T(0, -0.25, 0), "scale": 0.5}, "handbook": {"groupBy": ["ancientseeds-*"]}},
    "maxstacksize": 64,
    "creativeinventory": CREATIVE,
    "materialDensity": 450,
    "guiTransform": {"rotation": T(159, -152, 0), "origin": T(0.53, 0.37, 0.5), "scale": 1.99},
    "tpHandTransform": {"translation": T(-1.67, -1.25, -0.8), "rotation": T(70, 11, -65), "scale": 0.41},
    "groundTransform": {"translation": T(0, 0.2, 0), "rotation": T(-4, 8, 0), "origin": T(0.5, 0.5, 0.53), "scale": 1.92},
})
W('itemtypes/ancientgrain.json', {
    "code": "ancientgrain",
    "variantgroups": [{"code": "type", "states": TYPES}],
    "maxstacksize": 64,
    "behaviors": [{"name": "GroundStorable", "properties": {"layout": "Quadrants", "collisionBox": {"x1": 0, "y1": 0, "z1": 0, "x2": 1, "y2": 0.125, "z2": 1}}}],
    "shape": {"base": "game:item/resource/crushed/normal"},
    "texture": {"base": "theseoldbones:item/ancientgrain-{type}"},
    "creativeinventory": CREATIVE,
    "attributes": {
        "foodTags": ["grain"],
        "inContainerTexture": {"base": "theseoldbones:item/ancientgrain-{type}"},
        "nutritionPropsWhenInMeal": {"satiety": 240, "foodcategory": "Grain"},
        "groundStorageTransform": {"translation": T(0.025, -0.075, 0.025), "scale": 0.86},
        "handbook": {"groupBy": ["ancientgrain-*"]},
    },
    "nutritionProps": {"satiety": 60, "foodcategory": "Grain"},
    "transitionableProps": [{"type": "Perish", "freshHours": {"avg": 2160}, "transitionHours": {"avg": 224},
                             "transitionedStack": {"type": "item", "code": "game:rot"}, "transitionRatio": 1}],
    "materialDensity": 600,
    "guiTransform": {"translation": T(0, 0, 0), "rotation": T(-25, 45, 0), "origin": T(0.5, 0.1, 0.5), "scale": 2.6},
    "groundTransform": {"origin": T(0.5, 0, 0.5), "scale": 3.6},
})

# ---------------------------------------------------------------- pottery
RAW = ["blue", "fire", "red"]
FIRED_FROM = {"blue": "blue", "fire": "fire", "red": "earthyorange"}
FIRED = ["blue", "fire", "earthyorange"]
POTTERY = {
    # name, collision box height (px), radius px
    "amphora": (16, 5.5),
    "urn": (14.5, 6.5),
    "vase": (12, 3.5),
}
def cbox(h, r):
    lo, hi = (8 - r) / 16, (8 + r) / 16
    return {"x1": lo, "y1": 0, "z1": lo, "x2": hi, "y2": h / 16, "z2": hi}

def fired_tex(color, kind):
    return {"base": "game:block/clay/hardened/" + color, "overlays": ["theseoldbones:block/clay/%s-overlay" % kind]}

for kind, (h, r) in POTTERY.items():
    shape_name = "theseoldbones:block/clay/" + ("vase-empty" if kind == "vase" else kind)
    # raw (ground storable, fire it in a pit kiln)
    W('blocktypes/clay/%s-raw.json' % kind, {
        "code": kind,
        "class": "Block",
        "behaviors": [{"name": "GroundStorable", "properties": {"layout": "SingleCenter", "collisionBox": cbox(h, r)}},
                      {"name": "Unplaceable"}, {"name": "RightClickPickup"}],
        "variantgroups": [{"code": "color", "states": RAW}, {"code": "state", "states": ["raw"]}],
        "shape": {"base": shape_name},
        "textures": {"ceramic": {"base": "game:block/clay/{color}clay"}, "inside": {"base": "game:block/clay/{color}clay"}},
        "creativeinventory": CREATIVE,
        "blockmaterial": "Ceramic", "replaceable": 900, "resistance": 1.5, "lightAbsorption": 1, "maxStackSize": 4,
        "sidesolid": {"all": False}, "sideopaque": {"all": False}, "emitsideao": {"all": False},
        "sounds": CERAMIC_SOUNDS,
        "attributes": {"shelvable": True, "handbook": {"groupBy": [kind + "-*-{state}"]}},
        "combustiblePropsByType": {
            "%s-%s-raw" % (kind, c): {"meltingPoint": 600, "meltingDuration": 45, "smeltedRatio": 1, "smeltingType": "fire",
                                      "smeltedStack": {"type": "block", "code": "theseoldbones:%s-%s-fired" % (kind, FIRED_FROM[c])}, "requiresContainer": False}
            for c in RAW
        },
        "collisionbox": cbox(h, r), "selectionbox": cbox(h, r),
        "guiTransform": {"origin": T(0.5, h / 32, 0.5), "scale": 1.3 if h > 13 else 1.6},
        "groundTransform": {"origin": T(0.5, 0, 0.5), "scale": 2.4},
        "tpHandTransform": {"translation": T(-1, -0.6, -0.6), "scale": 0.5},
    })

# Amphora: big liquid container (20 L)
W('blocktypes/clay/amphora-fired.json', {
    "code": "amphora",
    "class": "BlockLiquidContainerTopOpened",
    "variantgroups": [{"code": "color", "states": FIRED}, {"code": "state", "states": ["fired"]}],
    "shape": {"base": "theseoldbones:block/clay/amphora"},
    "textures": {"ceramic": fired_tex("{color}", "amphora"), "inside": {"base": "theseoldbones:block/ancientpot-inside"}},
    "behaviors": [{"name": "GroundStorable", "properties": {"layout": "SingleCenter", "collisionBox": cbox(16, 5.5)}},
                  {"name": "Unplaceable"}, {"name": "RightClickPickup"}],
    "attributes": {
        "shelvable": False,
        "liquidContainerProps": {"capacityLitres": 20, "transferSizeLitres": 1, "emptyShapeLoc": "theseoldbones:shapes/block/clay/amphora",
                                 "opaqueContentShapeLoc": "game:shapes/block/basic/nothing", "liquidContentShapeLoc": "game:shapes/block/basic/nothing",
                                 "liquidMaxYTranslate": 0.05},
        "groundStorageTransform": {"origin": T(0.5, 0, 0.5), "scale": 1},
        "handbook": {"groupBy": ["amphora-*-{state}"]},
    },
    "creativeinventory": CREATIVE,
    "blockmaterial": "Ceramic", "replaceable": 900, "resistance": 1.5, "liquidSelectable": 1, "lightAbsorption": 1, "maxStackSize": 1,
    "sidesolid": {"all": False}, "sideopaque": {"all": False}, "emitsideao": {"all": False},
    "sounds": CERAMIC_SOUNDS,
    "collisionbox": cbox(16, 5.5), "selectionbox": cbox(16, 5.5),
    "heldTpIdleAnimation": "holdunderarm",
    "guiTransform": {"origin": T(0.5, 0.5, 0.5), "scale": 1.2},
    "groundTransform": {"origin": T(0.5, 0, 0.5), "scale": 2.2},
    "tpHandTransform": {"translation": T(-1, -0.6, -0.6), "rotation": T(5, -10, -15), "scale": 0.5},
})

# Urn: storage container (16 slots, keeps grain and vegetables longer)
W('blocktypes/clay/urn-fired.json', {
    "code": "urn",
    "class": "BlockGenericTypedContainer",
    "entityclass": "GenericTypedContainer",
    "behaviors": [{"name": "Lockable"}, {"name": "Container"}, {"name": "UnstableFalling"}],
    "variantgroups": [{"code": "color", "states": FIRED}, {"code": "state", "states": ["fired"]}],
    "shape": {"base": "theseoldbones:block/clay/urn"},
    "textures": {"ceramic": fired_tex("{color}", "urn"), "normal-ceramic": fired_tex("{color}", "urn")},
    "attributes": {
        "partialAttachable": True,
        "inventoryClassName": "chest",
        "defaultType": "normal", "types": ["normal"],
        "drop": {"normal": True},
        "quantitySlots": {"normal": 16},
        "dialogTitleLangCode": {"normal": "theseoldbones:urncontents"},
        "storageType": {"normal": 32},
        "retrieveOnly": {"normal": False},
        "spoilSpeedMulByFoodCat": {"normal": {"vegetable": 0.7, "grain": 0.45}},
        "shape": {"normal": "theseoldbones:block/clay/urn"},
        "variantByGroup": "color", "variantByGroupInventory": "color",
        "openSound": "game:sounds/block/vesselopen", "closeSound": "game:sounds/block/vesselclose",
        "handbook": {"groupBy": ["urn-*-{state}"]},
    },
    "blockmaterial": "Ceramic",
    "creativeinventoryStacks": [{"tabs": ["general", "almostmods"], "stacks": [
        {"type": "block", "code": "theseoldbones:urn-%s-fired" % c, "attributes": {"type": "normal"}} for c in FIRED]}],
    "replaceable": 1000, "resistance": 0.8, "maxStackSize": 1, "lightAbsorption": 0,
    "sideAo": {"all": False}, "sideopaque": {"all": False}, "sidesolid": {"all": False},
    "sounds": CERAMIC_SOUNDS,
    "collisionSelectionBox": cbox(14.5, 6.5),
    "heldTpIdleAnimation": "holdunderarm",
    "guiTransform": {"scale": 1.25},
    "tpHandTransform": {"translation": T(-1, -0.5, -0.5), "rotation": T(25, -20, -99), "scale": 0.56},
})

# Vase: holds a flower like a flowerpot and shows it off
W('blocktypes/clay/vase-fired.json', {
    "code": "vase",
    "class": "BlockPlantContainer",
    "entityClass": "PlantContainer",
    "behaviors": [{"name": "UnstableFalling", "properties": {"attachmentArea": {"x1": 6, "y1": 0, "z1": 6, "x2": 9, "y2": 0, "z2": 9}}}],
    "variantgroups": [{"code": "color", "states": FIRED}, {"code": "state", "states": ["fired"]}],
    "shape": {"base": "theseoldbones:block/clay/vase-empty"},
    "textures": {"ceramic": fired_tex("{color}", "vase"), "inside": {"base": "theseoldbones:block/ancientpot-inside"},
                 "soil": {"base": "theseoldbones:block/clay/vase-water"}},
    "attributes": {
        "sitHeight": 0.75,
        "plantContainerSize": "small",
        "filledShape": {"base": "theseoldbones:block/clay/vase-filled"},
        "fillHeight": 0.5,
        "allowOverlays": False,
        "shelvable": True,
        "displayable": {"shelf": {"size": {"width": 7, "height": 12, "length": 7}}},
        "handbook": {"groupBy": ["vase-*-{state}"]},
    },
    "doNotRenderAtLod2": True,
    "creativeinventory": CREATIVE,
    "blockmaterial": "Ceramic", "replaceable": 900, "resistance": 1.5, "lightAbsorption": 1, "maxStackSize": 8,
    "sidesolid": {"all": False}, "sideopaque": {"all": False}, "emitsideao": {"all": False},
    "sounds": CERAMIC_SOUNDS,
    "collisionbox": cbox(12, 3.5), "selectionbox": cbox(12, 3.5),
    "guiTransform": {"origin": T(0.5, 0.4, 0.5), "scale": 1.6},
    "tpHandTransform": {"translation": T(-1.25, -0.56, -1.16), "rotation": T(-111, 65, -95), "scale": 0.45},
})

# ---------------------------------------------------------------- skeleton parts, clay copies, sketches
PART_ITEM_COMMON = {
    "maxstacksize": 1,
    "creativeinventory": {"general": [""]},
    "shape": {"base": "theseoldbones:item/fossil/plate"},
    "textures": {"fossil": {"base": "theseoldbones:block/fossilbone"}, "stone": {"base": "theseoldbones:block/fossilbone"}},
    "behaviors": [{"name": "GroundStorable", "properties": {"layout": "SingleCenter"}}],
    "attributes": {"displaycaseable": True, "shelvable": True, "groundStorageTransform": {"origin": T(0.5, 0, 0.5), "scale": 1}},
    "guiTransform": {"rotation": T(-20, 45, 0), "origin": T(0.5, 0.3, 0.5), "scale": 1.6},
    "groundTransform": {"origin": T(0.5, 0, 0.5), "scale": 2.2},
    "tpHandTransform": {"translation": T(-0.9, -0.4, -0.6), "scale": 0.7},
    "fpHandTransform": {"rotation": T(10, 30, 0), "scale": 1.6},
}
W('itemtypes/fossilpart.json', dict(PART_ITEM_COMMON, code="fossilpart", **{"class": "TobFossilPart"}))
W('itemtypes/fossilreplica.json', dict(PART_ITEM_COMMON, code="fossilreplica", **{
    "class": "TobFossilReplica",
    "variantgroups": [{"code": "state", "states": ["raw", "fired"]}],
    "combustiblePropsByType": {"*-raw": {"meltingPoint": 400, "meltingDuration": 40, "smeltedRatio": 1, "smeltingType": "cook",
                                         "smeltedStack": {"type": "item", "code": "theseoldbones:fossilreplica-fired"}, "requiresContainer": False}},
}))
W('itemtypes/fossilsketch.json', {
    "code": "fossilsketch", "class": "TobFossilSketch",
    "maxstacksize": 1,
    "shape": {"base": "theseoldbones:item/schematic"},
    "textures": {"paper": {"base": "theseoldbones:item/sketch"}, "cord": {"base": "theseoldbones:item/schematic-cord"}},
    "creativeinventory": {"general": [""]},
    "guiTransform": {"rotation": T(-40, 30, 0), "origin": T(0.5, 0.1, 0.5), "scale": 1.6},
    "groundTransform": {"origin": T(0.5, 0, 0.5), "scale": 2.5},
})

os.makedirs(os.path.join(ROOT, 'recipes', 'grid'), exist_ok=True)
W('recipes/grid/replica-from-sketch.json', {
    "ingredientPattern": "S,C", "width": 1, "height": 2,
    "ingredients": {"S": {"type": "item", "code": "theseoldbones:fossilsketch"},
                    "C": {"type": "item", "code": "game:clay-*", "quantity": 4}},
    "output": {"type": "item", "code": "theseoldbones:fossilreplica-raw"},
})
W('recipes/grid/skeletonmount.json', {
    "ingredientPattern": "B_B,PPP", "width": 3, "height": 2,
    "ingredients": {"B": {"type": "item", "code": "game:bone"},
                    "P": {"type": "block", "code": "game:rockpolished-*"}},
    "output": {"type": "block", "code": "theseoldbones:skeletonmount-north"},
})

# panning: small fossils from sand, gravel and bony soil
os.makedirs(os.path.join(ROOT, 'patches'), exist_ok=True)
pan_patch = []
for key, mul in (("@(sand|gravel|sandwavy)-.*", 1.0), ("@(bonysoil|bonysoil-.*)", 2.0)):
    for code, ch in (("theseoldbones:fossil-shell", 0.02), ("theseoldbones:fossil-tooth", 0.015), ("theseoldbones:fossil-claw", 0.01)):
        pan_patch.append({"op": "add", "path": "/attributes/panningDrops/" + key + "/-", "file": "game:blocktypes/wood/pan.json",
                          "value": {"type": "item", "code": code, "chance": {"avg": ch * mul, "var": 0}}})
W('patches/pan-fossils.json', pan_patch)

# ---------------------------------------------------------------- lang
FOSSIL_NAMES = {"tooth": "Fossil tooth", "claw": "Fossil claw", "ammonite": "Ammonite fossil", "leaf": "Leaf fossil",
                "fern": "Fern fossil", "feather": "Feather fossil", "trilobite": "Trilobite fossil", "fish": "Fish fossil",
                "shell": "Shell fossil", "beetle": "Beetle in amber"}
FOSSIL_DESC = {"tooth": "A tooth made for tearing.",
               "claw": "A hooked claw, sharp even now.", "ammonite": "A coiled shell from a sea that is long gone.",
               "leaf": "A leaf pressed into stone.", "fern": "The frond of an ancient fern.",
               "feather": "Every barb of this feather is still visible.", "trilobite": "A little armoured sea crawler.",
               "fish": "A small fish, caught forever mid-swim.", "shell": "A ribbed sea shell.",
               "beetle": "A beetle sealed in golden amber."}
CROP_NAMES = {"frigid": "Frostspelt", "cold": "Tundra barley", "cool": "Mistgrain", "temperate": "Elder wheat", "warm": "Sunmillet", "hot": "Emberseed"}
lang = {"game:tabname-almostmods": "AlmostMods"}
for rock in SED:
    lang["block-fossilbone-" + rock] = "Fossil-bearing %s" % rock
    lang["block-geode-" + rock] = "Geode (%s)" % rock
for side in ("north", "east", "south", "west"):
    lang["block-skeletonmount-" + side] = "Skeleton mount"
lang["item-fossilpart"] = "Fossil bone"
lang["item-fossilreplica-raw"] = "Raw clay bone"
lang["item-fossilreplica-fired"] = "Clay bone"
lang["item-fossilsketch"] = "Bone sketch"
for k, v in {"raptor": "Raptor", "trex": "Tyrannosaur", "mosasaur": "Mosasaur", "plesiosaur": "Plesiosaur", "stegosaur": "Stegosaur", "triceratops": "Triceratops"}.items():
    lang["species-" + k] = v
for k, v in {"skull": "skull", "neck": "neck", "spine": "spine", "ribcage": "ribcage", "hips": "hips", "tail": "tail",
             "arml": "left arm", "armr": "right arm", "legl": "left leg", "legr": "right leg", "footl": "left foot", "footr": "right foot"}.items():
    lang["part-" + k] = v
for k, v in FOSSIL_NAMES.items():
    lang["item-fossil-" + k] = v
    lang["fossil-desc-" + k] = v and FOSSIL_DESC[k]
lang["block-ancientpot"] = "Forgotten pottery"
for t in TYPES:
    lang["item-ancientseeds-" + t] = "Ancient %s seeds" % CROP_NAMES[t].lower()
    lang["item-ancientgrain-" + t] = CROP_NAMES[t]
    for s in range(1, STAGES + 1):
        lang["block-crop-%s-%d" % (t, s)] = "Ancient %s crop" % CROP_NAMES[t].lower()
for kind in POTTERY:
    for c in RAW: lang["block-%s-%s-raw" % (kind, c)] = "Raw %s" % kind
    for c in FIRED: lang["block-%s-%s-fired" % (kind, c)] = kind.capitalize()
    lang["item-potteryschematic-" + kind] = "Pottery schematic: %s" % kind
    lang["pottery-" + kind] = kind
lang.update({
    "urncontents": "Urn contents",
    "partially-worked": "Partially worked {0}",
    "fossilbone-help": "Rock with old bones inside. Chisel it where you found it, or carry it home and chisel it on an anvil. The rock comes away in layers; slow down when bone starts to show.",
    "fossilbone-progress": "Rock chiselled away: {0}%",
    "error-chippedamber": "You cracked the amber!",
    "msg-partfreed": "You freed the {0} of a {1}!",
    "fossilpart-name": "{0} {1}",
    "fossilpart-help": "Right-click a skeleton mount to put it in place. While you hold it you learn its shape and can clay form a copy.",
    "replica-raw-name": "Raw clay {0} {1}",
    "replica-fired-name": "Clay {0} {1}",
    "replica-raw-help": "Bake it in a firepit to harden it.",
    "replica-fired-help": "Can stand in for a missing bone on a skeleton mount.",
    "sketch-name": "Sketch of a {0} {1}",
    "sketch-help": "Craft it with clay to shape a copy of the bone, then bake it.",
    "mount-help": "Place it, then right-click with fossil bones. Each one snaps into place on the full skeleton. Sneak + right-click with an empty hand takes the last bone back.",
    "mount-empty": "No bones mounted yet",
    "mount-status": "{0}: {1} of {2} bones",
    "mount-missing": "Missing: {0}",
    "blockhelp-mount-add": "Add a bone",
    "blockhelp-mount-sketch": "Sketch a missing bone (paper + charcoal)",
    "blockhelp-mount-take": "Take the last bone back",
    "error-mount-unfired": "Bake the clay bone first",
    "error-mount-species": "That bone belongs to a different skeleton",
    "error-mount-has": "That bone is already on the mount",
    "error-sketch-empty": "Mount some real bones first",
    "error-sketch-complete": "Nothing is missing",
    "error-sketch-toomany": "Too much is missing to sketch it ({0} bones). Find at least 7 first.",
    "msg-sketched": "You sketched the missing {0}.",
    "msg-complete": "The {0} skeleton is complete!",
    "msg-learnedshape": "You have studied the {0} of the {1}: you can now clay form a copy of it.",
    "prospect-help": "Hold it with paper in your other hand and right-click to sense buried skeletons.",
    "heldhelp-prospect": "Prospect for fossils (needs paper in the other hand)",
    "prospect-none": "You sketch the rock layers but sense no skeleton within {0} blocks.",
    "prospect-far": "You sense old bones to the {0}, about {1} blocks away.",
    "prospect-here": "Old bones lie right around here!",
    "prospect-depth": "They rest at about height {0}.",
    "dir-north": "north", "dir-northeast": "north-east", "dir-east": "east", "dir-southeast": "south-east",
    "dir-south": "south", "dir-southwest": "south-west", "dir-west": "west", "dir-northwest": "north-west",
    "blockhelp-chisel": "Chip away rock",
    "blockhelp-crack": "Crack open",
    "heldhelp-read": "Study the schematic",
    "error-needanvil": "Put it on an anvil to chisel it",
    "error-chipped": "You chipped the fossil!",
    "error-ruined": "The fossil crumbled away to dust",
    "quality-pristine": "Pristine",
    "quality-fine": "Fine",
    "quality-chipped": "Chipped",
    "geode-help": "Place it down and right-click it with a hammer to crack it open.",
    "pot-help": "Smash it open to see what was stored inside long ago.",
    "schematic-help": "Right-click to study it and learn a new clay forming pattern.",
    "msg-learned": "You studied the schematic. You can now clay form a {0}.",
    "msg-alreadyknown": "You already know how to make a {0}.",
    "msg-geodefound": "Something round fell out of the rock... a geode!",
    "seed-thrives": "Thrives between {0}°C and {1}°C (grows faster there)",
})
W('lang/en.json', lang)

# ---------------------------------------------------------------- modinfo
json.dump({
    "type": "code",
    "modid": "theseoldbones",
    "name": "These Old Bones",
    "authors": ["SniperGecko"],
    "description": "Dinosaur skeletons buried in the rock to chisel free and mount, fossils from panning to prospect with, rock-coloured geodes to crack open, forgotten pottery holding ancient seeds, and schematics for an amphora, an urn and a flower vase. Idea by SniperGecko; built with Claude (AI).",
    "version": VERSION,
    "side": "Universal",
    "requiredOnClient": True,
    "requiredOnServer": True,
    "dependencies": {"game": "1.22.0", "survival": ""},
}, open(os.path.join(BASE, 'modinfo.json'), 'w'), indent=2)
print('json generated')
