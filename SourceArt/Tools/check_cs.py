import sys, glob, os
import tree_sitter_c_sharp as tscs
from tree_sitter import Language, Parser
LANG = Language(tscs.language())
parser = Parser(LANG)
root = sys.argv[1]
bad = 0
files = sorted(glob.glob(os.path.join(root, '**', '*.cs'), recursive=True))
for f in files:
    src = open(f, 'rb').read()
    tree = parser.parse(src)
    errs = []
    def walk(n):
        if n.type == 'ERROR' or n.is_missing:
            errs.append(n)
            return
        for c in n.children:
            walk(c)
    walk(tree.root_node)
    if errs:
        bad += 1
        for e in errs[:5]:
            line = src.split(b'\n')[e.start_point[0]].decode('utf8', 'replace').strip()
            print(f"{os.path.relpath(f, root)}:{e.start_point[0]+1}:{e.start_point[1]+1} {'MISSING '+e.type if e.is_missing else 'ERROR'} | {line[:120]}")
print(f"{len(files)} files, {bad} with syntax errors")
