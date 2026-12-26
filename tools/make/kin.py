#!/usr/bin/env python3
"""Draws godot/core/Make/Wide/Kin.txt from WordNet 3.1: for each noun of a thing the nearest recipe we have.
  npm pack wordnet-db@3.1.14 && tar xzf wordnet-db-3.1.14.tgz && python3 tools/make/kin.py package/dict
A noun goes up from its first meanings to more general ones until it meets one of the anchors below. More special anchors win because they are met first."""
import sys, re, collections, os
D = sys.argv[1]; HERE = os.path.dirname(os.path.abspath(__file__)); WIDE = HERE + '/../../godot/core/Make/Wide/'
syn = {}; up = {}
for l in open(D + '/data.noun', encoding='utf8'):
    if l.startswith('  '): continue
    f = l.split(' | ')[0].split(); n = int(f[3], 16); syn[f[0]] = [f[4 + 2 * i] for i in range(n)]; p = 4 + 2 * n; k = int(f[p]); up[f[0]] = [f[p + 1 + 4 * i + 1] for i in range(k) if f[p + 1 + 4 * i] in ('@', '@i') and f[p + 1 + 4 * i + 2] == 'n']
senses = {}
for l in open(D + '/index.noun', encoding='utf8'):
    if l.startswith('  '): continue
    f = l.split(); n = int(f[2]); senses[f[0]] = f[-n:]
# recipe: meanings (word or word#number of the meaning) for which it stands, from special to general
A = {
 'dog': 'dog canine#2', 'wolf': 'wolf jackal wild_dog', 'fox': 'fox', 'cat': 'domestic_cat wildcat#3', 'tiger': 'big_cat feline', 'lion': 'lion', 'bear': 'bear carnivore mammal', 'panda': 'procyonid', 'polar bear': 'ice_bear', 'horse': 'horse equine', 'donkey': 'domestic_ass', 'zebra': 'zebra', 'cow': 'cattle bovine bovid', 'bull': 'bison old_world_buffalo', 'pig': 'swine peccary', 'sheep': 'sheep', 'goat': 'goat goat_antelope', 'elephant': 'elephant proboscidean', 'rhino': 'rhinoceros', 'hippo': 'hippopotamus', 'giraffe': 'giraffe', 'camel': 'camel', 'deer': 'deer antelope ungulate', 'rabbit': 'leporid lagomorph marsupial', 'mouse': 'mouse rat rodent insectivore', 'squirrel': 'squirrel', 'monkey': 'monkey ape primate', 'hedgehog': 'hedgehog porcupine echidna', 'crocodile': 'crocodilian_reptile lizard reptile', 'dragon': 'mythical_monster', 'turtle': 'turtle armadillo', 'frog': 'amphibian', 'coiled snake': 'snake eel worm invertebrate', 'snail': 'snail gastropod', 'spider': 'arachnid', 'butterfly': 'lepidopterous_insect', 'bee': 'hymenopterous_insect dipterous_insect', 'ladybird': 'beetle insect arthropod',
 'duck': 'duck waterfowl', 'swan': 'swan', 'chicken': 'chicken gallinaceous_bird', 'turkey': 'turkey peafowl pheasant', 'penguin': 'penguin', 'owl': 'owl', 'eagle': 'bird_of_prey', 'parrot': 'parrot', 'songbird': 'bird', 'crow': 'corvine_bird', 'pigeon': 'columbiform_bird larid', 'flamingo': 'wading_bird', 'ostrich': 'ratite',
 'fish': 'fish aquatic_vertebrate', 'shark': 'shark', 'clownfish': 'damselfish butterfly_fish', 'whale': 'whale cetacean', 'dolphin': 'dolphin#2 porpoise', 'octopus': 'cephalopod', 'crab': 'crab', 'lobster': 'lobster#2 crayfish shrimp#3 crustacean', 'starfish': 'starfish echinoderm', 'jellyfish': 'coelenterate', 'seal': 'pinniped_mammal sea_cow', 'shell': 'bivalve mollusk seashell',
 'apple': 'apple edible_fruit', 'pear': 'pear', 'orange': 'citrus peach#3', 'lemon': 'lemon lime#4', 'banana': 'banana#2', 'strawberry': 'berry', 'cherry': 'cherry#3', 'grapes': 'grape', 'watermelon': 'melon', 'pineapple': 'pineapple#2', 'tomato': 'tomato solanaceous_vegetable', 'carrot': 'carrot#3 root_vegetable vegetable', 'pumpkin': 'squash#2 pumpkin#2', 'mushroom': 'mushroom fungus', 'corn': 'corn#4 grain#2', 'bread': 'bread baked_goods', 'cake': 'cake#3 pastry dessert', 'biscuit': 'cookie cracker', 'cheese': 'cheese', 'egg': 'egg#2', 'burger': 'hamburger#1', 'sandwich': 'sandwich', 'pizza': 'pizza', 'hot dog': 'sausage', 'ice cream': 'frozen_dessert', 'lollipop': 'candy sweet#3', 'chocolate': 'chocolate#2', 'chicken leg': 'meat', 'sushi': 'sushi', 'bowl': 'bowl#3 dish#2 nutriment food', 'pot': 'pot cooking_utensil', 'frying pan': 'pan',
 'wooden chair': 'chair seat#3', 'sofa': 'sofa', 'armchair': 'armchair', 'stool': 'stool', 'bench': 'bench', 'table': 'table#2', 'desk': 'desk', 'bed': 'bed bedroom_furniture', 'wardrobe': 'wardrobe', 'cupboard': 'cabinet furniture', 'chest of drawers': 'chest_of_drawers', 'bookcase': 'bookcase', 'floor lamp': 'lamp source_of_illumination', 'candle': 'candle', 'lantern': 'lantern', 'mirror': 'mirror', 'rug': 'rug blanket curtain floor_cover', 'bottle': 'bottle beverage', 'jar': 'jar condiment', 'vase': 'vase', 'cup': 'cup mug coffee', 'teacup': 'tea', 'teapot': 'teapot', 'jug': 'pitcher#2', 'wine glass': 'glass#2 wine alcohol', 'plate': 'plate#4 crockery', 'bucket': 'bucket', 'barrel': 'barrel#2', 'basket': 'basket', 'treasure chest': 'chest#2', 'box': 'box container', 'suitcase': 'bag luggage', 'bathtub': 'bathtub plumbing_fixture', 'bin': 'ashcan',
 'car': 'car motor_vehicle vehicle', 'sports car': 'racer#2', 'van': 'van#5', 'truck': 'truck', 'bus': 'bus', 'tractor': 'tractor', 'digger': 'power_shovel earthmover', 'motorcycle': 'motorcycle', 'bicycle': 'bicycle', 'scooter': 'scooter#2', 'cart': 'wagon carriage#2 cart sled wheeled_vehicle', 'train': 'train', 'steam engine': 'locomotive', 'plane': 'airplane heavier-than-air_craft aircraft', 'airliner': 'airliner jet', 'helicopter': 'helicopter', 'balloon': 'lighter-than-air_craft', 'rocket': 'spacecraft', 'boat': 'boat', 'canoe': 'canoe', 'sailboat': 'sailboat', 'motorboat': 'motorboat', 'ship': 'ship vessel#2', 'sailing ship': 'sailing_vessel', 'submarine': 'submersible', 'raft': 'raft', 'skateboard': 'skateboard',
 'house': 'house dwelling building room', 'cottage': 'cottage', 'hut': 'hovel cabin shed', 'barn': 'farm_building', 'church': 'place_of_worship', 'tower': 'tower', 'castle': 'castle fortress palace', 'lighthouse': 'beacon#3', 'skyscraper': 'skyscraper', 'tent': 'tent', 'temple': 'temple', 'windmill': 'mill',
 'hammer': 'hammer hand_tool tool', 'screwdriver': 'screwdriver', 'spanner': 'wrench#3', 'saw': 'saw#2', 'spade': 'shovel', 'rake': 'rake#3', 'broom': 'cleaning_implement', 'paint brush': 'brush#2', 'ladder': 'ladder', 'scissors': 'shears cutter edge_tool', 'spoon': 'spoon cutlery tableware', 'fork': 'fork', 'key': 'key', 'umbrella': 'umbrella', 'anchor': 'anchor', 'pencil': 'writing_implement', 'compass': 'navigational_instrument', 'magnifying glass': 'lens#3', 'bell': 'bell', 'dice': 'die',
 'guitar': 'guitar stringed_instrument', 'violin': 'bowed_stringed_instrument', 'drum': 'drum percussion_instrument', 'piano': 'keyboard_instrument', 'trumpet': 'wind_instrument musical_instrument', 'flute': 'woodwind', 'xylophone': 'marimba', 'harp': 'harp', 'robot': 'automaton', 'computer': 'computer electronic_equipment', 'television': 'display#6 monitor#4', 'phone': 'telephone', 'camera': 'camera', 'clock': 'timepiece', 'watch': 'watch', 'washing machine': 'home_appliance', 'cooker': 'stove', 'fridge': 'refrigerator', 'radio': 'radio_receiver receiver', 'telescope': 'telescope', 'globe': 'planet', 'lawn mower': 'lawn_mower', 'sewing machine': 'textile_machine', 'crane': 'lifting_device',
 'person': 'person homo hominid', 'ball': 'ball sports_equipment', 'teddy bear': 'plaything', 'statue': 'sculpture', 'star': 'star', 'rock': 'rock mineral geological_formation', 'crown': 'crown#4', 'ring': 'jewelry', 'jewel': 'jewel', 'coin': 'coin', 'trophy': 'trophy', 'book': 'book publication', 'hat': 'hat headdress', 'shoe': 'shoe footwear', 'boot': 'boot', 'glasses': 'spectacles', 'flag': 'flag', 'flower': 'flower', 'cactus': 'cactus', 'tree': 'tree', 'fir': 'conifer', 'palm tree': 'palm#3', 'bush': 'shrub', 'flowers in a pot': 'houseplant vascular_plant plant#2', 'bone': 'bone', 'skull': 'skull', 'unicorn': 'imaginary_being', 'street lamp': 'streetlight', 'traffic sign': 'signboard',
 # whole classes, met only when nothing nearer was: a kimono is a garment, a pharmacy a shop, paella a dish
 'shirt': 'shirt undergarment garment clothing', 'dress': 'dress gown robe skirt', 'cloak': 'cloak coat overgarment', 'trousers': 'trouser', 'scarf': 'scarf neckwear', 'glove': 'glove handwear', 'sock': 'hosiery', 'helmet': 'helmet', 'mask': 'mask', 'towel': 'towel', 'pillow': 'cushion', 'blanket': 'bedclothes fabric',
 'shop': 'place_of_business', 'stadium': 'stadium', 'brick wall': 'wall', 'barrier': 'barrier obstruction', 'bridge': 'bridge', 'stage': 'platform', 'gate': 'gate', 'greenhouse': 'greenhouse', 'factory': 'plant#1', 'tunnel': 'passageway', 'mountain': 'natural_elevation', 'pond': 'body_of_water', 'waterfall': 'waterfall', 'hole': 'natural_depression excavation',
 'soup': 'soup stew porridge', 'salad': 'salad', 'spaghetti': 'pasta', 'dinosaur': 'dinosaur', 'bat': 'bat', 'caterpillar': 'larva worm',
 'toolbox': 'kit equipment', 'generator': 'machine', 'gear': 'mechanism', 'picture': 'picture', 'letter': 'document', 'rope': 'cord', 'chain': 'chain', 'net': 'net', 'perfume': 'toiletry', 'first aid kit': 'medicine#2', 'planet': 'celestial_body', 'nest': 'nest', 'leaf': 'leaf', 'microphone': 'microphone', 'test tube': 'laboratory_apparatus', 'fireplace': 'fireplace', 'window': 'window', 'door': 'door', 'staircase': 'stairway', 'elevator': 'elevator', 'puppet': 'puppet',
 'mouse ': '', 'weapon': 'weapon ammunition explosive_device military_vehicle projectile missile#2 rocket gun'}
wide = {'room', 'garment', 'clothing', 'nutriment', 'food', 'mammal', 'invertebrate', 'reptile', 'tool', 'cutter', 'edge_tool', 'electronic_equipment', 'vehicle', 'machine', 'equipment', 'kit', 'mechanism', 'fabric', 'geological_formation', 'body_of_water', 'natural_elevation', 'place_of_business', 'obstruction', 'barrier', 'document', 'celestial_body', 'cord'}; loose = set()   # met here a word must be a noun first of all: bark, dive and pitch are not things
anchor = {}; missing = []
for r, words in A.items():
    for w in words.split():
        w, _, k = w.partition('#'); s = senses.get(w)
        if not s or len(s) < int(k or 1): missing.append((r, w, k)); continue
        if w in wide: loose.add(s[int(k or 1) - 1])
        if k: anchor[s[int(k) - 1]] = r; continue
        anchor.setdefault(s[0], r)
if '-v' in sys.argv: print('missing', missing)
# meanings that are not wanted even though they hang under an anchor
stop = {senses[w][0] for w in ('body_part', 'plant_part', 'food_grain') if w in senses}
physical = {s for w in ('object', 'food', 'living_thing') for s in senses[w][:2]}
def climb(s, cache={}):
    if s in cache: return cache[s]
    cache[s] = None; seen = {s}; q = collections.deque([(s, 0)]); r = None
    while q:
        t, d = q.popleft()
        if t in anchor: r = (d, anchor[t], t in loose); break
        if t in stop: break
        for u in up[t]:
            if u not in seen: seen.add(u); q.append((u, d + 1))
    cache[s] = r; return r
have = set()
for l in open(WIDE + 'Names.txt'):
    if l.startswith('#'): continue
    n, _, rest = l.partition(':'); have.add(n.strip()); have.update(x.split('>')[0].strip() for x in rest.split(','))
real = {w for l in open(WIDE + 'Real.txt') if l[0] != '#' for w in l.partition(':')[2].split()}   # words that occur in the counted texts
for l in open(WIDE + 'Likes.txt'):
    if l[0] != '#': have.update(x.strip() for x in l.split(':')[0].split(','))
often = collections.defaultdict(collections.Counter)   # how often as noun (1), verb, adjective
for l in open(D + '/index.sense'):
    f = l.split(); w, _, k = f[0].partition('%'); often[w][k[0]] += int(f[3])
out = collections.defaultdict(list)
for w, ss in senses.items():
    n = w.replace('_', ' ')
    if not re.fullmatch(r"[a-z]{3,}( [a-z]{2,})?", n) or n in have or n in ('six', 'four', 'two', 'three', 'five', 'seven', 'eight', 'nine', 'ten', 'one'): continue
    for k, s in enumerate(ss[:2]):   # the second meaning only if the first is no thing we know
        r = climb(s)
        if r and r[1] == 'person' and not (k == 0 and ' ' not in n and re.search(r'(er|or|ist|man|woman|ian|eer|nun|monk)$', n) and often[w]['1'] >= often[w]['2']) and (n not in real or n == 'self' or often[w]['1'] < 2 or often[w]['1'] <= often[w]['2'] + often[w]['3'] + often[w]['5'] + often[w]['4']): r = None   # forty thousand trades and characters: only those one meets in a text
        if r and r[2] and (k > 0 and often[w]['1'] > 3 or often[w]['2'] + often[w]['3'] + often[w]['5'] >= max(1, often[w]['1'])): r = None
        if r: out[r[1].strip()].append(n); break
notice = [l[2:].strip().split(' ', 1)[-1] if re.match(r'^\s+\d+ ', l) else l.strip() for l in open(D + '/data.noun') if l.startswith('  ')]
with open(WIDE + 'Kin.txt', 'w') as f:
    f.write('# Nearest kin: recipe: words. Drawn by tools/make/kin.py from WordNet 3.1; do not edit by hand (Names.txt is for that).\n'); f.writelines('# ' + l + '\n' for l in notice)
    for r in sorted(out): f.write(r + ':' + ','.join(sorted(out[r])) + '\n')
print(sum(map(len, out.values())), 'words for', len(out), 'recipes,', os.path.getsize(WIDE + 'Kin.txt') // 1024, 'KB')
if '-v' in sys.argv:
    for r in sorted(out): print(f'{r:18} {len(out[r]):5}', ', '.join(out[r][:: max(1, len(out[r]) // 7)][:8]))
