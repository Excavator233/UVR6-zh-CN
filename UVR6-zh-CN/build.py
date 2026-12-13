from pathlib import Path
import xml.etree.ElementTree as ET
import hashlib
import re
import subprocess
import sys

import PySide6
from PySide6.QtCore import QCoreApplication, QTranslator

ROOT = Path(__file__).resolve().parent
QT = Path(PySide6.__file__).parent
APP = QCoreApplication([])


def require(condition, message):
    if not condition:
        raise ValueError(message)


def build(name):
    ts = ROOT / (name + '.ts')
    qm = ts.with_suffix('.qm')
    catalog = {}
    for ctx in ET.parse(ts).findall('context'):
        for msg in ctx.findall('message'):
            source = msg.findtext('source')
            text = msg.findtext('translation')
            key = (ctx.findtext('name'), source)
            require(key not in catalog and text and not msg.find('translation').get('type'), key)
            for pattern in (r'\{[^{}]*\}', r'\n', r'<[^>]+>', r'https?://[a-zA-Z0-9_./?=&#-]+'):
                require(sorted(re.findall(pattern, source)) == sorted(re.findall(pattern, text)), key)
            catalog[key] = text
    if name == 'uvr6_zh':
        require(len(catalog) == 3035, 'Unexpected message count')
        if len(sys.argv) > 1:
            original = ET.parse(sys.argv[1])
            keys = [(c.findtext('name'), m.findtext('source')) for c in original.findall('context') for m in c.findall('message')]
            require(keys == list(catalog), 'Incompatible UVR template')
    compiler = QT / ('lrelease.exe' if sys.platform == 'win32' else 'lrelease')
    subprocess.run([compiler, ts, '-qm', qm], check=True)
    translator = QTranslator()
    require(translator.load(str(qm)), qm)
    for key, expected in catalog.items():
        require(translator.translate(*key) == expected, key)
    print(f'{name}: {len(catalog)} Qt lookups OK')
    return hashlib.sha256(qm.read_bytes()).hexdigest() + '  ' + qm.name + '\n'


if __name__ == '__main__':
    hashes = ''.join(build(name) for name in ('uvr6_zh', 'qtbase_zh'))
    (ROOT / 'SHA256SUMS').write_text(hashes, encoding='ascii', newline='\n')
