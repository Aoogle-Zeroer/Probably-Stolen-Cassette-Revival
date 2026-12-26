"""Read-only comparison of Probably Stolen ES3 inventory snapshots."""
import json
import re
import sys
from pathlib import Path


def decode(value):
    # The game also escapes typographic quotes, which JSON does not require.
    return json.JSONDecoder(strict=False).raw_decode(value.replace('\\“', '“').replace('\\”', '”'))[0]


def inspect(path):
    data = Path(path).read_text(encoding='utf-8-sig')

    def inventory(key):
        raw = data.split('"' + key + '":', 1)[1]
        return decode(decode(raw))['saveItems']

    player = inventory('cassettePlayerInvJSON')
    machine = player[1]
    tapes = []
    for idx, node in zip(machine['childItems'], machine['childItemInventoryNode'], strict=True):
        item = player[idx]
        assert item['uuid'] == idx
        shape = item['itemModifiedShape']
        position = tuple(shape[f'<{field}>k__BackingField'] for field in ('minX', 'minY', 'orientation', 'flipped'))
        tapes.append((node, item['identifier'], item['uniqueId'], position, sum(shape['data'])))
    assert len(tapes) == len(player)-2
    print(Path(path).name, 'tiles', {n:sum(t[-1] for t in tapes if t[0]==n) for n in set(t[0] for t in tapes)})
    print('player', [(k,v['internalValueString'] or v['valueInt']) for k,v in zip(machine['_keys'],machine['_values']) if 'PLAYING' in k or 'STATE_INT' in k])
    print('binding',re.findall(r'power_of_music:assignment\.v1.{0,80}',data))
    bag = inventory('mainInvJSON')
    cells = []
    for item in bag:
        if item['identifier'].startswith('energy_credit'):
            tags = dict(zip(item['_keys'], item['_values']))
            cells.append((item['identifier'], item['uniqueId'], item['uuid'] in bag[0]['childItems'],
                          tags.get('power_source_item_energy', {}).get('valueInt')))
    print('cells', len(cells), 'direct', [i for i in cells if i[2]])
    return tapes, sorted(cells)


base = inspect(sys.argv[1])
print('tapes',base[0])
for path in sys.argv[2:]:
    current = inspect(path)
    print('tape sequence and positions unchanged', base[0] == current[0], 'battery list unchanged',base[1] == current[1])
