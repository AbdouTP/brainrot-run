"""Static validation of the generated Unity project (no Unity needed).

Checks: every file/folder has a .meta, GUIDs are unique, every GUID reference in YAML
assets resolves, referenced fileIDs match the target type, and serialized field names of
ScriptableObjects / MonoBehaviours exist in the C# classes (including nested types).
"""
import os
import re
import sys

ROOT = sys.argv[1] if len(sys.argv) > 1 else os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
errors, warnings = [], []

# ---------------------------------------------------------------- metas and guids
guid_to_path = {}
for base in ("Assets",):
    for root, dirs, files in os.walk(os.path.join(ROOT, base)):
        for name in dirs + files:
            full = os.path.join(root, name)
            if name.endswith(".meta"):
                target = full[:-5]
                if not os.path.exists(target):
                    errors.append("orphan meta: " + os.path.relpath(full, ROOT))
                txt = open(full, encoding="utf-8").read()
                m = re.search(r"^guid: ([0-9a-f]{32})$", txt, re.M)
                if not m:
                    errors.append("meta without guid: " + full)
                    continue
                g = m.group(1)
                if g in guid_to_path:
                    errors.append(f"duplicate guid {g}: {guid_to_path[g]} / {target}")
                guid_to_path[g] = os.path.relpath(target, ROOT)
            else:
                if not os.path.exists(full + ".meta"):
                    errors.append("missing meta: " + os.path.relpath(full, ROOT))

# ---------------------------------------------------------------- references
REF = re.compile(r"\{fileID: (-?\d+), guid: ([0-9a-f]{32}), type: (\d)\}")
TEXT_EXT = (".mat", ".asset", ".prefab", ".unity", ".meta")
ref_count = 0


def meta_text(path):
    return open(os.path.join(ROOT, path + ".meta"), encoding="utf-8").read()


for root, dirs, files in os.walk(ROOT):
    if "/Library" in root:
        continue
    for f in files:
        if not f.endswith(TEXT_EXT):
            continue
        full = os.path.join(root, f)
        rel = os.path.relpath(full, ROOT)
        txt = open(full, encoding="utf-8").read()
        for fid, g, typ in REF.findall(txt):
            if g.startswith("0000000000000000"):
                continue
            ref_count += 1
            tgt = guid_to_path.get(g)
            if tgt is None:
                errors.append(f"{rel}: unresolved guid {g} (fileID {fid})")
                continue
            fid = int(fid)
            ext = os.path.splitext(tgt)[1].lower()
            ok = True
            if fid == 2100000:
                ok = ext == ".mat"
            elif fid == 11400000:
                ok = ext == ".asset"
            elif fid == 11500000:
                ok = ext == ".cs"
            elif fid == 8300000:
                ok = ext in (".wav", ".ogg")
            elif fid == 4800000:
                ok = ext == ".shader"
            elif fid == 2800000:
                ok = ext == ".png"
            elif fid == 21300000:
                ok = ext == ".png" and "textureType: 8" in meta_text(tgt)
            elif ext == ".prefab":
                ok = ("&%d\n" % fid) in open(os.path.join(ROOT, tgt), encoding="utf-8").read()
            if not ok:
                errors.append(f"{rel}: fileID {fid} does not match target {tgt}")

# ---------------------------------------------------------------- serialized fields
CS = {}
for root, dirs, files in os.walk(os.path.join(ROOT, "Assets/Scripts")):
    for f in files:
        if f.endswith(".cs"):
            CS[os.path.join(root, f)] = open(os.path.join(root, f), encoding="utf-8").read()

FIELD = re.compile(r"^\s*(?:\[[^\]]*\]\s*)*public\s+(?!static|const|override|abstract|virtual|event)"
                   r"([\w<>\[\],\. ]+?)\s+(\w+)\s*(?:=[^;]*)?;", re.M)


def class_body(name):
    for path, src in CS.items():
        m = re.search(r"(?:class|struct)\s+%s\b[^{]*\{" % name, src)
        if not m:
            continue
        i, depth = m.end(), 1
        while depth and i < len(src):
            depth += {"{": 1, "}": -1}.get(src[i], 0)
            i += 1
        return src[m.end():i - 1], src[m.start():m.end()]
    return None, None


def fields_of(name):
    body, head = class_body(name)
    if body is None:
        return None
    # strip nested types/methods: keep only depth-0 lines
    flat, depth = [], 0
    for line in body.split("\n"):
        if depth == 0:
            flat.append(line)
        depth += line.count("{") - line.count("}")
    out = {}
    for t, n in FIELD.findall("\n".join(flat)):
        if "NonSerialized" in t:
            continue
        out[n] = t.strip()
    nonser = re.findall(r"\[System\.NonSerialized\][^;]*?(\w+)\s*;", "\n".join(flat))
    for n in nonser:
        out.pop(n, None)
    base = re.search(r":\s*(\w+)", head)
    if base and base.group(1) not in ("MonoBehaviour", "ScriptableObject"):
        parent = fields_of(base.group(1))
        if parent:
            out.update(parent)
    return out


def element_type(t):
    m = re.match(r"List<(\w+)>", t)
    if m:
        return m.group(1)
    if t.endswith("[]"):
        return t[:-2]
    return t


def check_block(lines, start, indent, cls, rel):
    """Checks keys at `indent` belonging to class cls. Returns index after the block."""
    fields = fields_of(cls)
    if fields is None:
        return start
    i = start
    while i < len(lines):
        line = lines[i]
        if not line.strip():
            i += 1
            continue
        cur = len(line) - len(line.lstrip(" "))
        stripped = line.strip()
        if cur < indent or (cur == indent and stripped.startswith("- ") and indent > 0 and False):
            break
        if cur == indent and not stripped.startswith("- "):
            key = stripped.split(":", 1)[0]
            if key not in fields:
                errors.append(f"{rel}: field '{key}' not found in {cls}")
                i += 1
                continue
            et = element_type(fields[key])
            nested = fields_of(et) if et not in ("int", "float", "string", "bool") else None
            i += 1
            if nested is not None and i < len(lines) and lines[i].lstrip().startswith("- "):
                # list of serializable objects
                item_indent = len(lines[i]) - len(lines[i].lstrip(" "))
                while i < len(lines) and lines[i].strip() and (len(lines[i]) - len(lines[i].lstrip(" "))) >= item_indent:
                    l2 = lines[i]
                    ind2 = len(l2) - len(l2.lstrip(" "))
                    if ind2 == item_indent and l2.lstrip().startswith("- "):
                        k = l2.lstrip()[2:].split(":", 1)[0]
                        if ":" in l2 and not l2.lstrip()[2:].startswith("{") and k not in nested:
                            errors.append(f"{rel}: field '{k}' not found in {et}")
                    elif ind2 == item_indent + 2 and not l2.lstrip().startswith("- "):
                        k = l2.strip().split(":", 1)[0]
                        if k not in nested:
                            errors.append(f"{rel}: field '{k}' not found in {et}")
                    i += 1
            continue
        i += 1
    return i


SCRIPT_REF = re.compile(r"m_Script: \{fileID: 11500000, guid: ([0-9a-f]{32}), type: 3\}")
checked = 0
for root, dirs, files in os.walk(os.path.join(ROOT, "Assets")):
    for f in files:
        if not f.endswith((".asset", ".prefab", ".unity")):
            continue
        full = os.path.join(root, f)
        rel = os.path.relpath(full, ROOT)
        docs = open(full, encoding="utf-8").read().split("\n--- ")
        for doc in docs:
            m = SCRIPT_REF.search(doc)
            if not m:
                continue
            cs = guid_to_path.get(m.group(1))
            if cs is None:
                continue
            cls = os.path.splitext(os.path.basename(cs))[0]
            src = CS.get(os.path.join(ROOT, cs), "")
            if not re.search(r"class\s+%s\b" % cls, src):
                errors.append(f"{rel}: script {cs} has no class {cls}")
                continue
            lines = doc.split("\n")
            idx = next(i for i, l in enumerate(lines) if l.startswith("  m_EditorClassIdentifier:")) + 1
            check_block(lines, idx, 2, cls, rel)
            checked += 1

print(f"files with meta-guid: {len(guid_to_path)}  references checked: {ref_count}  components checked: {checked}")
for w in warnings:
    print("WARN", w)
for e in errors:
    print("ERROR", e)
print("RESULT:", "PASS" if not errors else f"FAIL ({len(errors)} errors)")
sys.exit(1 if errors else 0)
