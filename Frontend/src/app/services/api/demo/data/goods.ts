import { CatalogName } from '@services/api/products-api.service';
import { Look } from './drawings';
import { Kept, scenario } from './scenario';

/** What the demo shop sells. The brands are invented. */
export interface Good {
  id: string;
  name: string;
  brandId: string;
  typeId: string;
  price: number;
  stock: number;
  isActive: boolean;
  description: string;
  look: Look;
  pictureIds: string[];
}

export const lowStock = 5;

export const brands = new Kept<CatalogName[]>('brands', () => [
  { id: 'b1', name: 'Hollowpine' },
  { id: 'b2', name: 'Murrelind' },
  { id: 'b3', name: 'Ostervane' },
  { id: 'b4', name: 'Quillfrost' },
  { id: 'b5', name: 'Skarnfeld' },
  { id: 'b6', name: 'Tverrlia' },
]);

export const types = new Kept<CatalogName[]>('types', () => [
  { id: 't1', name: 'Boards' },
  { id: 't2', name: 'Boots' },
  { id: 't3', name: 'Gloves' },
  { id: 't4', name: 'Hats' },
]);

type Row = [
  name: string,
  brand: number,
  type: number,
  price: number,
  stock: number,
  drawing: Look['drawing'],
  main: string,
  second: string,
  description: string,
];

const rows: Row[] = [
  [
    'Longridge 158',
    1,
    1,
    42900,
    14,
    'boardRidge',
    '#33475c',
    '#d9d3c5',
    'A directional board for deep snow and steep forest. The nose is wider than the tail, so it floats without leaning back. The poplar core keeps it light on the way up.',
  ],
  [
    'Evenfall 154',
    5,
    1,
    38900,
    3,
    'boardBands',
    '#a9472b',
    '#e6dccb',
    'An all-mountain board that forgives a late turn. It is camber between the feet and flat at the ends, which holds on ice and does not catch an edge at slow speed.',
  ],
  [
    'Tarn 149',
    6,
    1,
    34900,
    0,
    'boardHalf',
    '#4f6757',
    '#d8a84e',
    'A short and soft board for the park and for lighter riders. Both ends have the same shape, so it rides the same in both directions.',
  ],
  [
    'Coldwater Split 161',
    4,
    1,
    74900,
    6,
    'boardHalf',
    '#3c3b3a',
    '#e0703f',
    'Splits into two skis for the climb and locks back together at the top. It comes with skins that are already cut to size.',
  ],
  [
    'First Tracks 142',
    2,
    1,
    19900,
    22,
    'boardBands',
    '#8fa9b5',
    '#2f4256',
    'For the first season. The edges are lifted a little at the contact points, where beginners fall most often.',
  ],
  [
    'Halden Lace',
    1,
    2,
    24900,
    17,
    'bootLaces',
    '#5b4a3f',
    '#cdb795',
    'A stiff boot with normal laces, which are easy to replace anywhere. The liner molds to the foot when it is warm.',
  ],
  [
    'Bracken Dial',
    5,
    2,
    31900,
    9,
    'bootDial',
    '#3b4a44',
    '#c9cdc4',
    'One dial tightens the whole boot, also with gloves on. Medium stiff, for all-day riding.',
  ],
  [
    'Northgate Strap',
    3,
    2,
    27900,
    4,
    'bootStraps',
    '#7e8a92',
    '#33404b',
    'Two straps instead of laces, and a warm felt liner. The sole has the profile of a hiking boot for the way to the lift.',
  ],
  [
    'Slush Low',
    2,
    2,
    16900,
    31,
    'bootLaces',
    '#b5563a',
    '#ead9c4',
    'A soft boot for the park and for spring. It dries over night, because the liner comes out.',
  ],
  [
    'Pathfinder Glove',
    4,
    3,
    8900,
    40,
    'glove',
    '#33475c',
    '#d8a84e',
    'Leather palm, waterproof back, and a cuff that goes over the sleeve. The index finger works on a phone.',
  ],
  [
    'Skein Mitten',
    2,
    3,
    7400,
    12,
    'mitten',
    '#9c3f3a',
    '#e9dfcf',
    'Fingers stay warmer together. There is a thin glove inside, so nobody stands with bare hands when the binding is stuck.',
  ],
  [
    'Rime Liner',
    6,
    3,
    2900,
    0,
    'glove',
    '#8b8782',
    '#4a4846',
    'A thin merino glove for mild days, or to wear under a mitten.',
  ],
  [
    'Forester Glove',
    5,
    3,
    6900,
    18,
    'glove',
    '#4f6757',
    '#c8b592',
    'Goat leather that gets softer every winter. Put some wax on it once a year.',
  ],
  [
    'Drift Mitten',
    3,
    3,
    9900,
    8,
    'mitten',
    '#5d6b78',
    '#e0703f',
    'Down on the back of the hand and synthetic filling in the palm, where down would be pressed flat.',
  ],
  [
    'Cairn Beanie',
    1,
    4,
    3400,
    55,
    'hatPom',
    '#33475c',
    '#e9dfcf',
    'Lambswool from one farm, knitted twice as thick over the ears. The pom comes off for the washing machine.',
  ],
  [
    'Watch Cap',
    6,
    4,
    2400,
    60,
    'hatPlain',
    '#c08a35',
    '#3c3b3a',
    'A plain ribbed hat that fits under a helmet. It is made of merino, so it does not scratch.',
  ],
  [
    'Gale Flap Hat',
    3,
    4,
    4900,
    7,
    'hatFlaps',
    '#6b5344',
    '#e4d8c3',
    'For the chairlift in the wind. The flaps button up over the top when it gets warmer.',
  ],
  [
    'Two-Tone Pom',
    4,
    4,
    2900,
    26,
    'hatPom',
    '#a9472b',
    '#8fa9b5',
    'Recycled cotton and wool, a little longer than usual, to fold once or twice.',
  ],
];

export const goods = new Kept<Good[]>('goods', () =>
  rows.map(([name, brand, type, price, stock, drawing, main, second, description], index) => {
    const id = `p${index + 1}`;
    return {
      id,
      name,
      brandId: `b${brand}`,
      typeId: `t${type}`,
      price,
      stock,
      isActive: !scenario().switchedOff?.includes(id),
      description,
      look: { drawing, main, second },
      pictureIds: [`${id}-whole`, `${id}-near`],
    };
  }),
);

/** By the name in lower case, sign by sign, as the server compares it. */
export function byName(a: CatalogName, b: CatalogName): number {
  const [first, second] = [a.name.toLowerCase(), b.name.toLowerCase()];
  if (first === second) return a.id < b.id ? -1 : 1;
  return first < second ? -1 : 1;
}

export const nameOf = (list: Kept<CatalogName[]>, id: string) =>
  list.value.find((one) => one.id === id)?.name ?? '';

/** Changes the stock of several products at once, or returns those of which there are too few and changes nothing. */
export function moveStock(changes: { productId: string; quantity: number }[]): string[] {
  const after = new Map(goods.value.map(({ id, stock }) => [id, stock]));
  for (const { productId, quantity } of changes) {
    after.set(productId, (after.get(productId) ?? 0) + quantity);
  }
  const short = [...after].filter(([, stock]) => stock < 0).map(([id]) => id);
  if (short.length === 0) {
    goods.value = goods.value.map((good) => ({ ...good, stock: after.get(good.id) ?? good.stock }));
  }
  return short;
}
