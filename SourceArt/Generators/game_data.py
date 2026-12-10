"""Single source of truth for content shared by the asset generators."""

RARITY_COLORS = {
    "Common": "#9AA5B1",
    "Rare": "#3FA9F5",
    "Epic": "#B455F2",
    "Legendary": "#FFB21E",
}

# Each character: palette slots (shared layout per character) + default/alt skin colours.
# Common slots used by the builder: eye_white, pupil, shine, mouth, tongue, glove, shoe,
# shoe_accent, limb, plus character specific ones.
COMMON_SLOTS = {
    "eye_white": "#FFFFFF",
    "pupil": "#1B1B24",
    "shine": "#FFFFFF",
    "mouth": "#4A1520",
    "tongue": "#FF6F7F",
    "glove": "#FFFFFF",
    "teeth": "#FFFFFF",
    "brow": "#2B1A12",
}

CHARACTERS = [
    {
        "id": "pomodoro", "name": "Pomodoro Rapido", "rarity": "Common", "price": 0,
        "desc": "Une tomate survoltée qui court plus vite que sa sauce.",
        "voice": "pomodoro",
        "skins": [
            {"id": "classic", "name": "Classique", "price": 0, "colors": {
                "body": "#EE3B2F", "body_dark": "#B8261C", "leaf": "#3DB84A", "leaf_dark": "#25803A",
                "limb": "#2E8B3E", "shoe": "#FFFFFF", "shoe_accent": "#2F7BFF", "accent": "#2F7BFF",
                "accent2": "#FFFFFF"}},
            {"id": "golden", "name": "Pomodoro Doré", "price": 900, "colors": {
                "body": "#FFC531", "body_dark": "#D9931A", "leaf": "#7A4BD6", "leaf_dark": "#53309A",
                "limb": "#53309A", "shoe": "#1E1E28", "shoe_accent": "#FFC531", "accent": "#E8326B",
                "accent2": "#FFE68A"}},
        ],
    },
    {
        "id": "baguettino", "name": "Baguettino Furioso", "rarity": "Common", "price": 1500,
        "desc": "Toujours énervé, toujours croustillant.",
        "voice": "baguettino",
        "skins": [
            {"id": "classic", "name": "Classique", "price": 0, "colors": {
                "body": "#D99A4E", "body_dark": "#A9672A", "cut": "#F6DDA4", "limb": "#8A5524",
                "shoe": "#E8322B", "shoe_accent": "#FFFFFF", "accent": "#1F2A5C", "scarf": "#E8322B",
                "scarf2": "#FFFFFF"}},
            {"id": "burnt", "name": "Baguette Brûlée", "price": 900, "colors": {
                "body": "#5B3A24", "body_dark": "#2E1C11", "cut": "#C98B4F", "limb": "#2E1C11",
                "shoe": "#FF7A1A", "shoe_accent": "#1E1E1E", "accent": "#111111", "scarf": "#FF7A1A",
                "scarf2": "#FFD15C"}},
        ],
    },
    {
        "id": "gattino", "name": "Gattino Gelato", "rarity": "Rare", "price": 4000,
        "desc": "Mi-chat, mi-glace, 100 % rafraîchissant.",
        "voice": "gattino",
        "skins": [
            {"id": "classic", "name": "Fraise", "price": 0, "colors": {
                "body": "#F9A8CB", "body_dark": "#E27AA8", "cone": "#E7A955", "cone_dark": "#B57A31",
                "limb": "#B57A31", "shoe": "#FFFFFF", "shoe_accent": "#F05A9D", "nose": "#FF5F8F",
                "ear_in": "#FF7FB0", "accent": "#7A3B1D"}},
            {"id": "mint", "name": "Menthe Choco", "price": 1600, "colors": {
                "body": "#8FE3C3", "body_dark": "#56B996", "cone": "#E7A955", "cone_dark": "#B57A31",
                "limb": "#6B3E1E", "shoe": "#5A3420", "shoe_accent": "#8FE3C3", "nose": "#4A2A18",
                "ear_in": "#5A3420", "accent": "#3A2214"}},
        ],
    },
    {
        "id": "bananito", "name": "Bananito Bandito", "rarity": "Rare", "price": 6000,
        "desc": "Il vole les pièces… mais seulement pour toi.",
        "voice": "bananito",
        "skins": [
            {"id": "classic", "name": "Classique", "price": 0, "colors": {
                "body": "#FFD93B", "body_dark": "#E2AE16", "tip": "#5E4022", "mask": "#1D1D25",
                "hat": "#2A2A33", "hat_band": "#E8322B", "limb": "#7A5A2A", "shoe": "#3A2A1A",
                "shoe_accent": "#E8322B", "scarf": "#E8322B", "stache": "#4A2E14"}},
            {"id": "ripe", "name": "Banane Tigrée", "price": 1600, "colors": {
                "body": "#F2B53A", "body_dark": "#9C5B1A", "tip": "#2B1A0C", "mask": "#E8322B",
                "hat": "#F4F1E8", "hat_band": "#1D1D25", "limb": "#2B1A0C", "shoe": "#F4F1E8",
                "shoe_accent": "#1D1D25", "scarf": "#1D9BF0", "stache": "#2B1A0C"}},
        ],
    },
    {
        "id": "pinguino", "name": "Pinguino Pizzaiolo", "rarity": "Epic", "price": 12000,
        "desc": "Le seul pingouin qui livre des pizzas en courant.",
        "voice": "pinguino",
        "skins": [
            {"id": "classic", "name": "Classique", "price": 0, "colors": {
                "body": "#262A36", "body_dark": "#14161E", "belly": "#F6F6F2", "beak": "#FF9A1F",
                "hat": "#FFFFFF", "scarf": "#E8322B", "limb": "#262A36", "shoe": "#FF9A1F",
                "shoe_accent": "#E07A10", "crust": "#E8B45A", "sauce": "#E2392C", "cheese": "#FFD966",
                "pepperoni": "#B3261E"}},
            {"id": "royal", "name": "Pingouin Royal", "price": 2600, "colors": {
                "body": "#2B3FA8", "body_dark": "#1A2770", "belly": "#FFF4D6", "beak": "#FFC531",
                "hat": "#FFC531", "scarf": "#8E2BD6", "limb": "#2B3FA8", "shoe": "#FFC531",
                "shoe_accent": "#E0A010", "crust": "#E8B45A", "sauce": "#E2392C", "cheese": "#FFD966",
                "pepperoni": "#B3261E"}},
        ],
    },
    {
        "id": "toasterino", "name": "Toasterino Bombastico", "rarity": "Epic", "price": 15000,
        "desc": "Grille-pain explosif : ses toasts décollent à chaque saut.",
        "voice": "toasterino",
        "skins": [
            {"id": "classic", "name": "Turquoise", "price": 0, "colors": {
                "body": "#4FC7CC", "body_dark": "#2E9196", "metal": "#D9E1E8", "slot": "#2B2F38",
                "toast": "#F2C27B", "crust": "#B9772F", "limb": "#2E9196", "shoe": "#E8322B",
                "shoe_accent": "#FFFFFF", "knob": "#FF5F5F"}},
            {"id": "retro", "name": "Rétro Rouge", "price": 2600, "colors": {
                "body": "#E8322B", "body_dark": "#A61E19", "metal": "#F4F1E8", "slot": "#2B2F38",
                "toast": "#F2C27B", "crust": "#6B3E1E", "limb": "#A61E19", "shoe": "#2B2F38",
                "shoe_accent": "#FFC531", "knob": "#FFC531"}},
        ],
    },
    {
        "id": "ananas", "name": "Ananas Astronauta", "rarity": "Legendary", "price": 30000,
        "desc": "Revenu de l'espace pour battre ton record.",
        "voice": "ananas",
        "skins": [
            {"id": "classic", "name": "Mission Sol", "price": 0, "colors": {
                "body": "#F4B23C", "body_dark": "#C98318", "stud": "#B9721A", "leaf": "#3FB54E",
                "leaf_dark": "#23803A", "suit": "#F4F6FA", "suit_dark": "#B9C2CF", "visor": "#2EC5FF",
                "limb": "#F4F6FA", "shoe": "#B9C2CF", "shoe_accent": "#FF5F3A", "antenna": "#FF3B3B"}},
            {"id": "galaxy", "name": "Galaxie", "price": 4000, "colors": {
                "body": "#7B5CFF", "body_dark": "#4A2FC2", "stud": "#2EE6FF", "leaf": "#FF4FD8",
                "leaf_dark": "#B82FA0", "suit": "#1E1E2E", "suit_dark": "#0E0E18", "visor": "#FF4FD8",
                "limb": "#1E1E2E", "shoe": "#2EE6FF", "shoe_accent": "#FF4FD8", "antenna": "#2EE6FF"}},
        ],
    },
    {
        "id": "melanzana", "name": "Melanzana Mafiosa", "rarity": "Legendary", "price": 40000,
        "desc": "Le parrain du potager. On ne refuse rien à Melanzana.",
        "voice": "melanzana",
        "skins": [
            {"id": "classic", "name": "Don Classique", "price": 0, "colors": {
                "body": "#6E3FA6", "body_dark": "#45236E", "leaf": "#4CA64C", "leaf_dark": "#2E7A33",
                "hat": "#33333D", "hat_band": "#121216", "glasses": "#111116", "stache": "#1A1A1F",
                "gold": "#FFC531", "limb": "#45236E", "shoe": "#111116", "shoe_accent": "#5A5A66"}},
            {"id": "white", "name": "Don Blanc", "price": 4000, "colors": {
                "body": "#6E3FA6", "body_dark": "#45236E", "leaf": "#4CA64C", "leaf_dark": "#2E7A33",
                "hat": "#F4F1E8", "hat_band": "#E8322B", "glasses": "#E8322B", "stache": "#1A1A1F",
                "gold": "#FFC531", "limb": "#45236E", "shoe": "#F4F1E8", "shoe_accent": "#E8322B"}},
        ],
    },
]

# Shared colour palette for every prop / obstacle / pickup (8x8 swatches).
PROP_PALETTE = [
    # row 0 - neutrals
    "#FFFFFF", "#E6E6EA", "#B8BCC6", "#7D828F", "#4A4E5A", "#2A2D35", "#141519", "#F4E9D8",
    # row 1 - reds / pinks
    "#FF4A3D", "#D62F27", "#FF7A6B", "#FF5FA2", "#FFA7CF", "#C2186B", "#7A1030", "#FFD3C9",
    # row 2 - oranges / yellows
    "#FF9A1F", "#E0700A", "#FFC531", "#FFE066", "#F2B33D", "#C98318", "#FFF2B3", "#E7A955",
    # row 3 - greens
    "#5DD35A", "#3DB84A", "#25803A", "#145A27", "#A8E86A", "#2EC4A0", "#9AD9A0", "#6B8E23",
    # row 4 - blues
    "#2FA8FF", "#2F6BFF", "#1D3FA8", "#8FD3FF", "#2EE6FF", "#5B6CFF", "#0F2A66", "#CDEBFF",
    # row 5 - purples
    "#B455F2", "#7B3FD6", "#4A2399", "#D9B3FF", "#FF4FD8", "#6E3FA6", "#2D1452", "#F0E1FF",
    # row 6 - browns / earth
    "#A0663A", "#7A4A24", "#5A3420", "#C98B4F", "#D9B38C", "#8C6239", "#3A2214", "#E8C9A0",
    # row 7 - special
    "#E8D8B8", "#D2A679", "#B5674A", "#E06C3C", "#88C6E8", "#FFE9F3", "#8A6BBE", "#FFDAA0",
]
PROP_COLORS = {
    "white": 0, "light_gray": 1, "gray": 2, "dark_gray": 3, "charcoal": 4, "asphalt": 5, "black": 6, "cream": 7,
    "red": 8, "dark_red": 9, "salmon": 10, "pink": 11, "light_pink": 12, "magenta": 13, "wine": 14, "peach": 15,
    "orange": 16, "dark_orange": 17, "yellow": 18, "light_yellow": 19, "gold": 20, "dark_gold": 21, "pale_yellow": 22, "waffle": 23,
    "green": 24, "mid_green": 25, "dark_green": 26, "forest": 27, "lime": 28, "teal": 29, "mint": 30, "olive": 31,
    "blue": 32, "royal": 33, "navy": 34, "sky": 35, "cyan": 36, "periwinkle": 37, "deep_navy": 38, "ice": 39,
    "purple": 40, "violet": 41, "indigo": 42, "lavender": 43, "hot_pink": 44, "eggplant": 45, "night": 46, "pale_lilac": 47,
    "wood": 48, "dark_wood": 49, "chocolate": 50, "tan": 51, "sand": 52, "brown": 53, "dark_choc": 54, "beige": 55,
    "desert_sand": 56, "clay": 57, "terracotta": 58, "rust": 59, "glass": 60, "frosting": 61, "grape": 62, "apricot": 63,
}

BIOMES = [
    {"id": "city", "name": "Brainrot City", "fog": "#BFE3FF", "sky_top": "#5BB8FF", "sky_bottom": "#D8F0FF",
     "light": "#FFF4E0", "ambient": "#8FA8C8", "curve": (0.0012, 0.0016)},
    {"id": "tropical", "name": "Tropical World", "fog": "#BFF5F0", "sky_top": "#27C2E8", "sky_bottom": "#E6FFF8",
     "light": "#FFF1C9", "ambient": "#86B8B0", "curve": (-0.0016, 0.0014)},
    {"id": "desert", "name": "Desert Chaos", "fog": "#FFD9A8", "sky_top": "#FF9E5E", "sky_bottom": "#FFE8C2",
     "light": "#FFE2B0", "ambient": "#C2967A", "curve": (0.0018, 0.0012)},
    {"id": "candy", "name": "Candy World", "fog": "#FFD6F0", "sky_top": "#FF8FD2", "sky_bottom": "#FFF0FA",
     "light": "#FFF0F6", "ambient": "#C9A2C2", "curve": (-0.0014, 0.0018)},
]

POWERUPS = [
    {"id": "magnet", "name": "Aimant à pièces", "desc": "Attire toutes les pièces proches.", "base": 10.0, "per_level": 2.0},
    {"id": "shield", "name": "Bouclier", "desc": "Encaisse une collision à ta place.", "base": 12.0, "per_level": 2.5},
    {"id": "turbo", "name": "Turbo", "desc": "Fonce à toute vitesse, invincible !", "base": 6.0, "per_level": 1.0},
    {"id": "multiplier", "name": "Pièces x2", "desc": "Chaque pièce compte double.", "base": 12.0, "per_level": 2.5},
]
