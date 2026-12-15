#!/usr/bin/env python3
"""Sanity checks for Vintage-E assets: JSON parses, variant codes expand, every texture/shape exists,
every vintagee: code used in recipes exists, every lang key the code uses is translated, every
class/behaviour/entity named in JSON is registered in C#."""
import itertools, json, os, re, sys

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..")
A = os.path.join(ROOT, "assets", "vintagee")
SRC = os.path.join(ROOT, "src")
errors = []

def load(path):
    try:
        return json.load(open(path, encoding="utf-8"))
    except Exception as e:
        errors.append(f"{path}: {e}"); return None

def expand(obj):
    groups = obj.get("variantgroups") or []
    states = [[(g["code"], s) for s in g["states"]] for g in groups]
    for combo in itertools.product(*states) if states else [()]:
        code = "-".join([obj["code"]] + [s for _, s in combo])
        yield code, dict(combo)

def wild(pattern, code):
    return re.fullmatch(re.escape(pattern).replace(r"\*", ".*"), code) is not None

def by_type(obj, key, code):
    if key in obj: return obj[key]
    bt = obj.get(key + "ByType") or {}
    for pat, val in bt.items():
        if wild(pat, code): return val
    return None

def subst(s, variant):
    return re.sub(r"\{(\w+)\}", lambda m: variant.get(m.group(1), m.group(0)), s)

def local(path):
    """Path inside this mod for an asset reference, or None for another domain (game assets can't be checked here)."""
    if ":" in path:
        dom, path = path.split(":", 1)
        if dom != "vintagee": return None
    return path

codes = {}
for kind in ("itemtypes", "blocktypes"):
    for f in sorted(os.listdir(os.path.join(A, kind))):
        obj = load(os.path.join(A, kind, f))
        if not obj: continue
        for code, variant in expand(obj):
            codes[code] = kind
            texs = []
            t = by_type(obj, "texture", code)
            if t: texs.append(t["base"])
            ts = by_type(obj, "textures", code) or {}
            texs += [v["base"] for v in ts.values()]
            for tex in texs:
                if local(tex) is None: continue
                p = os.path.join(A, "textures", subst(local(tex), variant) + ".png")
                if not os.path.exists(p): errors.append(f"{code}: missing texture {p}")
            sh = by_type(obj, "shape", code)
            if sh and local(sh["base"]) is not None:
                p = os.path.join(A, "shapes", subst(local(sh["base"]), variant) + ".json")
                if not os.path.exists(p): errors.append(f"{code}: missing shape {p}")
                else:
                    shape = load(p)
                    for k, v in (shape or {}).get("textures", {}).items():
                        dom, path = v.split(":", 1) if ":" in v else ("vintagee", v)
                        if dom == "vintagee" and not os.path.exists(os.path.join(A, "textures", path + ".png")):
                            errors.append(f"shape {p}: missing texture {v}")

cs = ""
# The source the lang-key check reads: not the conversion-method self-test, whose "vintagee:..." strings are the codes
# of methods, units and tools it makes up for its test files (vintagee:press, vintagee:testpower...), not lang keys.
cs_lang = ""
for dp, _, fs in os.walk(SRC):
    for f in fs:
        if not f.endswith(".cs"): continue
        text = open(os.path.join(dp, f), encoding="utf-8").read()
        cs += text
        if f != "SelfTestMethods.cs": cs_lang += text
registered = set(re.findall(r'Register(?:Item|Block|BlockEntity|CollectibleBehavior)Class\("(\w+)"', cs))
vanilla_classes = {"ItemAxe", "ItemHoe", "ItemHammer", "ItemShears", "ItemKnife", "ItemChisel", "ItemScythe", "ItemProspectingPick", "ItemSpear", "ItemBow", "ItemArrow", "EntityDeconstructTool", "Item", "Block", "GroundStorable", "AnimationAuthoritative", "Wearable", "GenericTypedContainer", "Container", "HeldBag", "GroundStoredHeldBag", "Lockable", "BlockGeneric", "BlockContainer", "Unstable", "HorizontalOrientable", "OmniRotatable", "BlockFirepit", "Ignitable", "HeatSource", "FirepitAmbient", "TemperatureSensitive", "interpolateposition"}
for kind in ("itemtypes", "blocktypes"):
    for f in os.listdir(os.path.join(A, kind)):
        obj = load(os.path.join(A, kind, f)) or {}
        names = [obj.get("class"), obj.get("entityClass")] + list((obj.get("classByType") or {}).values())
        for bl in [obj.get("behaviors") or []] + list((obj.get("behaviorsByType") or {}).values()):
            names += [b["name"] for b in bl]
        for n in filter(None, names):
            if n not in registered and n not in vanilla_classes:
                errors.append(f"{f}: class/behaviour '{n}' is not registered")

nrecipes = 0
for f in sorted(os.listdir(os.path.join(A, "recipes", "grid"))):
    for r in load(os.path.join(A, "recipes", "grid", f)) or []:
        nrecipes += 1
        pat = r["ingredientPattern"].replace(",", "")
        if len(pat) != r["width"] * r["height"]: errors.append(f"{f} {r.get('name')}: pattern length")
        for ch in pat:
            if ch not in " _" and ch not in r["ingredients"]: errors.append(f"{f} {r.get('name')}: no ingredient for '{ch}'")
        for ing in list(r["ingredients"].values()) + [r["output"]]:
            dom, code = ing["code"].split(":", 1)
            want = "itemtypes" if ing.get("type", "block") == "item" else "blocktypes"
            if dom == "vintagee":
                if code not in codes: errors.append(f"{f} {r.get('name')}: unknown code {ing['code']}")
                elif codes[code] != want: errors.append(f"{f} {r.get('name')}: {ing['code']} is a {codes[code]} entry but type says {ing.get('type', 'block')}")

entity_codes = set()
for f in os.listdir(os.path.join(A, "entities")):
    obj = load(os.path.join(A, "entities", f))
    if obj: entity_codes.update(code for code, _ in expand(obj))

lang = load(os.path.join(A, "lang", "en.json")) or {}
# The game reads every text it shows in chat, a tooltip or the handbook as formatting tags, and writes an error to
# the log for a ">" that closes nothing, a "</x>" that was never opened, or a tag still open when the game's own
# formatting around the text closes (it then shows the text wrongly or not at all). Vintage Doctor lists such texts
# under the mod. "A -> B" was one (loop-header, until 1.26.7): write "A to B", or &gt; / &lt; where the character
# itself has to show. "/emc set <value>" was another (28 texts until 1.29.11): the game takes <value> for a tag that
# is never closed. A placeholder is written with single angle quotes, ‹value›, which every font of the game has and
# which mean nothing to it, so the text is right in chat, in a window, in the console and in a saved file alike.
# The tags are the ones VtmlUtil.Richtextify knows (game 1.22.7); the reading is VtmlParser.Tokenize's.
VTML_TAGS = {"a", "br", "clear", "code", "font", "hk", "hotkey", "i", "icon", "itemstack", "strong"}

def tag_problems(text):
    """What the game would trip over in a text it reads as formatting, in words; empty when it is fine."""
    problems, stack = [], []
    for m in re.finditer(r"<([^<>]*)>", text):
        inner = m.group(1)
        closing = inner.startswith("/")
        name = (inner[1:] if closing else inner).strip().split(" ")[0].rstrip("/")
        if name not in VTML_TAGS:
            problems.append(f"has '<{inner}>', which the game reads as a formatting tag (and it isn't one): write a placeholder as \u2039{inner}\u203a")
            continue
        if closing:
            if not stack: problems.append(f"closes <{name}> that was never opened")
            elif stack[-1] != name: problems.append(f"closes <{name}> while <{stack[-1]}> is still open")
            if stack: stack.pop()
        elif name != "br" and not inner.endswith("/"): stack.append(name)
    if stack: problems.append("opens " + ", ".join(f"<{n}>" for n in stack) + " and never closes it")
    rest = re.sub(r"<[^<>]*>", "", text)
    if ">" in rest: problems.append("has a '>' that isn't part of a tag (the game reads it as one): write &gt; or use words")
    if "<" in rest: problems.append("has a '<' that isn't part of a tag (the game reads it as one): write &lt; or use words")
    return problems

for key, text in lang.items():
    if not isinstance(text, str) or ("<" not in text and ">" not in text): continue
    for problem in tag_problems(text): errors.append(f"lang: {key} {problem}")
# The game puts a command's description into its own help (/help emc, the command handbook) as formatting too, and
# the usage lines of /emc help go to chat: no < or > in those either.
for m in re.finditer(r'\.(WithDescription|WithAdditionalInformation|WithExamples)\(\s*"((?:[^"\\]|\\.)*)"', cs):
    if "<" in m.group(2) or ">" in m.group(2):
        errors.append(f"code: a command's {m.group(1)[4:]} has a '<' or '>' (the game shows it as formatting): {m.group(2)[:70]}...")
for m in re.finditer(r'\(\s*"(/emc [^"]*)"\s*,\s*"cmdhelp-', cs):
    if "<" in m.group(1) or ">" in m.group(1):
        errors.append(f"code: the usage line '{m.group(1)}' of /emc help has a '<' or '>': write a placeholder as \u2039name\u203a")
# Not the self-test's text.Contains("vintagee:diag-...") checks: those look for a key that was left untranslated
# in a report (the start of a family of keys), and aren't keys themselves. They made this script fail, and
# build/package.sh with it.
# Nor the names of events (const string ...Event = "vintagee:..."), which are codes too.
for key in set(re.findall(r'(?<!Contains\()(?<!Event = )"vintagee:([a-z0-9-]+)"', cs_lang)):
    if key.endswith("-") or key in codes or key in entity_codes: continue  # item/block/entity codes, not lang keys
    if key not in lang: errors.append(f"lang: missing key {key}")
for code in re.findall(r'Fail\(player, "(\w+)"', cs):
    if "error-" + code not in lang: errors.append(f"lang: missing error-{code}")
for f in os.listdir(os.path.join(A, "blocktypes")):
    for v in re.findall(r'"vintagee:([a-z0-9-]+)"', open(os.path.join(A, "blocktypes", f)).read()):
        if v not in lang: errors.append(f"lang: missing key {v} (from {f})")
for code, kind in codes.items():
    key = ("item-" if kind == "itemtypes" else "block-") + code
    if key not in lang: errors.append(f"lang: missing name {key}")

load(os.path.join(ROOT, "modinfo.json"))
load(os.path.join(A, "config", "vintagee-emc.json"))

# ProjectETextures: every texture the swap list names exists on both sides, every override names real codes.
look = load(os.path.join(A, "config", "vintagee-projecte-look.json")) or {}
def tex_exists(ref):
    p = local(ref)
    return p is not None and os.path.exists(os.path.join(A, "textures", p + ".png"))
for ours, theirs in (look.get("textures") or {}).items():
    if not tex_exists(ours): errors.append(f"projecte look: Vintage-E texture {ours} doesn't exist")
    if not tex_exists(theirs): errors.append(f"projecte look: ProjectE texture {theirs} doesn't exist")
known = {"vintagee:" + c for c in list(codes) + list(entity_codes)}
for o in look.get("overrides") or []:
    if not any(wild(o["code"], c) for c in known): errors.append(f"projecte look: override {o['code']} matches nothing")
    for ref in list((o.get("textures") or {}).values()) + [o[k] for k in ("sprite",) if k in o]:
        if not tex_exists(ref): errors.append(f"projecte look: {o['code']} texture {ref} doesn't exist")
    if "shape" in o and not os.path.exists(os.path.join(A, "shapes", local(o["shape"]) + ".json")): errors.append(f"projecte look: shape {o['shape']} doesn't exist")
# Look = New: every override names real codes, its model is there and every texture code the model uses has a texture;
# Vintage-E textures must exist (the game's are checked by the server test against the game client).
newlook = load(os.path.join(A, "config", "vintagee-new-look.json")) or {}
for ours, theirs in (newlook.get("textures") or {}).items():
    if not tex_exists(ours): errors.append(f"new look: Vintage-E texture {ours} doesn't exist")
    if not theirs.startswith("game:") and not tex_exists(theirs): errors.append(f"new look: texture {theirs} doesn't exist")
for o in newlook.get("overrides") or []:
    if not any(wild(o["code"], c) for c in known): errors.append(f"new look: override {o['code']} matches nothing")
    texs = o.get("textures") or {}
    for ref in texs.values():
        if not ref.startswith("game:") and not tex_exists(ref): errors.append(f"new look: {o['code']} texture {ref} doesn't exist")
    if "shape" in o:
        sp = os.path.join(A, "shapes", local(o["shape"]) + ".json")
        if not os.path.exists(sp):
            errors.append(f"new look: shape {o['shape']} doesn't exist"); continue
        used = set(re.findall(r'"texture":\s*"#([^"]+)"', open(sp).read()))
        for code in used - set(texs):
            errors.append(f"new look: {o['code']} model uses #{code} but names no texture for it")
for s in ("charge", "uncharge", "heal", "destruct", "power", "transmute", "watermagic", "windmagic"):
    if not os.path.exists(os.path.join(A, "sounds", "projecte", s + ".ogg")): errors.append(f"projecte sound {s}.ogg is missing")

print(f"{len(codes)} item/block codes, {nrecipes} recipes, {len(lang)} lang keys, {len(registered)} registered classes")
if errors:
    print("\n".join("ERROR " + e for e in errors)); sys.exit(1)
print("assets OK")
