# Writes latest.json for an installer: latest.py <version> <TVScreen-Setup-x.y.z.exe>
import hashlib, json, os, sys
b = open(sys.argv[2], 'rb').read()
json.dump({"version": sys.argv[1], "file": os.path.basename(sys.argv[2]), "size": len(b), "sha256": hashlib.sha256(b).hexdigest()}, open(os.path.join(os.path.dirname(sys.argv[2]) or '.', 'latest.json'), 'w'), indent=1)
