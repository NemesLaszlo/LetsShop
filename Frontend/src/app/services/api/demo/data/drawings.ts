/**
 * Drawn winter sports gear for the demo products. Every shape is a filled path in a square of 320 x 320, so that they can also
 * be drawn elsewhere: `main` and `second` are the two colors of the product, the others are the same for all.
 */

type Paint = 'main' | 'second' | 'dark' | 'shade' | 'light';
type Shape = readonly [paint: Paint, path: string];

interface Part {
  /** The outline. Everything in `shapes` ends at its edge. */
  outline: string;
  paint: Paint;
  shapes?: readonly Shape[];
  /** Degrees around the middle, and how far it is moved afterwards. */
  turn?: number;
  move?: readonly [x: number, y: number];
}

export interface Look {
  drawing: keyof typeof drawings;
  main: string;
  second: string;
}

const paints: Record<Exclude<Paint, 'main' | 'second'>, string> = {
  dark: '#2e2d2b',
  shade: 'rgba(0,0,0,.16)',
  light: 'rgba(255,255,255,.26)',
};

const board =
  'M160 14C183 14 192 34 192 58C191 96 189 128 189 160C189 192 191 224 192 262C192 286 183 306 160 306C137 306 128 286 128 262C129 224 131 192 131 160C131 128 129 96 128 58C128 34 137 14 160 14Z';
/** Where the bindings are screwed on. */
const inserts =
  'M147 98a3 3 0 1 0 6 0a3 3 0 1 0-6 0ZM167 98a3 3 0 1 0 6 0a3 3 0 1 0-6 0ZM147 116a3 3 0 1 0 6 0a3 3 0 1 0-6 0ZM167 116a3 3 0 1 0 6 0a3 3 0 1 0-6 0ZM147 204a3 3 0 1 0 6 0a3 3 0 1 0-6 0ZM167 204a3 3 0 1 0 6 0a3 3 0 1 0-6 0ZM147 222a3 3 0 1 0 6 0a3 3 0 1 0-6 0ZM167 222a3 3 0 1 0 6 0a3 3 0 1 0-6 0Z';

/** Two boards next to each other: one shows its base, the other its top. */
function boards(base: readonly Shape[], top: readonly Shape[]): readonly Part[] {
  return [
    { outline: board, paint: 'second', shapes: base, turn: 11, move: [-40, 0] },
    {
      outline: board,
      paint: 'main',
      shapes: [...top, ['shade', inserts]],
      turn: 11,
      move: [40, 0],
    },
  ];
}

const boot =
  'M108 64C108 54 115 48 125 47L190 41C201 40 209 47 210 58L216 148C217 164 224 174 238 180L262 190C282 198 290 212 290 232V250H88V228C101 196 108 120 108 64Z';
const sole =
  'M84 246H292V260C292 272 284 280 272 280H250L246 272H226L222 280H196L192 272H172L168 280H142L138 272H122L118 280H104C92 280 84 272 84 260Z';

function bootWith(...closing: readonly Shape[]): readonly Part[] {
  return [
    {
      outline: boot,
      paint: 'main',
      shapes: [
        ['second', 'M60 0H240V82L60 92Z'],
        ['shade', 'M60 88L240 78V86L60 96Z'],
        ['second', 'M236 170C222 192 218 220 222 260H300V160Z'],
        ['shade', 'M60 176C108 178 138 204 140 260H60Z'],
        ...closing,
      ],
    },
    { outline: sole, paint: 'dark' },
  ];
}

const fingers =
  'M100 118a14 14 0 0 1 28 0V210H100ZM131 88a15 15 0 0 1 30 0V210H131ZM164 76a15 15 0 0 1 30 0V210H164ZM197 92a14 14 0 0 1 28 0V210H197Z';
const palm =
  'M100 172H225V196L250 158A15 15 0 0 1 276 173L236 238C230 247 222 252 211 252H116C106 252 100 246 100 236Z';
const mitten =
  'M98 156C98 104 122 72 160 72C199 72 224 104 224 156V194L249 156A15 15 0 0 1 275 171L235 238C229 247 221 252 210 252H114C104 252 98 246 98 236Z';
const cuff = 'M106 246H219L228 298C229 304 225 308 219 308H107C101 308 97 304 98 298Z';

/** The thumb stands out on one side, so the middle of a glove is not that of its fingers. */
const glovePlace = [-27, -28] as const;

const dome = 'M66 214C66 126 102 78 160 78C218 78 254 126 254 214Z';
const brim =
  'M64 202H256C264 202 270 208 270 216V252C270 260 264 266 256 266H64C56 266 50 260 50 252V216C50 208 56 202 64 202Z';
const ribs =
  'M72 202h5v64h-5ZM94 202h5v64h-5ZM116 202h5v64h-5ZM138 202h5v64h-5ZM160 202h5v64h-5ZM182 202h5v64h-5ZM204 202h5v64h-5ZM226 202h5v64h-5ZM248 202h5v64h-5Z';
const pom =
  'M160 24C169 19 180 24 183 33C193 36 198 47 193 57C198 67 192 78 182 80C178 89 167 93 160 87C153 93 142 89 138 80C128 78 122 67 127 57C122 47 127 36 137 33C140 24 151 19 160 24Z';

const drawings = {
  boardBands: boards(
    [['main', 'M100 206L220 176V210L100 240Z']],
    [
      ['second', 'M100 150L220 110V146L100 186Z'],
      ['light', 'M100 198L220 158V168L100 208Z'],
    ],
  ),
  boardRidge: boards(
    [['main', 'M100 112L142 66L160 90L186 54L220 96V0H100Z']],
    [
      ['second', 'M100 246L138 186L158 214L184 164L220 226V320H100Z'],
      ['light', 'M184 164L172 187L183 182L194 190Z'],
    ],
  ),
  boardHalf: boards(
    [['light', 'M160 0H220V320H160Z']],
    [
      ['second', 'M100 0H220V134C186 146 146 146 100 134Z'],
      ['light', 'M100 134C146 146 186 146 220 134V142C186 154 146 154 100 142Z'],
    ],
  ),
  bootLaces: bootWith(
    ['shade', 'M176 92L214 88L222 172L190 186Z'],
    [
      'light',
      'M164 104L216 96V103L164 111ZM166 124L218 115V122L166 131ZM168 144L220 134V141L168 151ZM172 164L222 153V160L172 171Z',
    ],
  ),
  bootDial: bootWith(
    ['shade', 'M170 92L220 88V104L172 110ZM174 146L226 134V148L176 162Z'],
    ['dark', 'M178 122a17 17 0 1 0 34 0a17 17 0 1 0-34 0Z'],
    ['light', 'M188 122a7 7 0 1 0 14 0a7 7 0 1 0-14 0Z'],
  ),
  bootStraps: bootWith(
    ['second', 'M140 112L222 100V120L142 134ZM144 154L226 138V158L148 176Z'],
    ['dark', 'M150 109L166 107L168 131L152 134ZM156 151L172 148L174 172L158 175Z'],
  ),
  glove: [
    {
      outline: fingers,
      paint: 'main',
      shapes: [['second', 'M96 60H230V106H96Z']],
      move: glovePlace,
    },
    {
      outline: palm,
      paint: 'main',
      shapes: [
        [
          'light',
          'M112 184H212C216 184 218 187 217 190L214 202C213 206 211 207 208 207H117C114 207 112 205 111 202L108 190C107 187 109 184 112 184Z',
        ],
        ['shade', 'M90 232H290V252H90Z'],
      ],
      move: glovePlace,
    },
    {
      outline: cuff,
      paint: 'second',
      shapes: [['shade', 'M90 268H240V278H90Z']],
      move: glovePlace,
    },
  ],
  mitten: [
    {
      outline: mitten,
      paint: 'main',
      shapes: [
        ['second', 'M90 60H230V126C190 142 140 142 90 126Z'],
        ['light', 'M90 126C140 142 190 142 230 126V136C190 152 140 152 90 136Z'],
        ['shade', 'M90 232H290V252H90Z'],
      ],
      move: glovePlace,
    },
    {
      outline: cuff,
      paint: 'second',
      shapes: [['shade', 'M90 268H240V278H90Z']],
      move: glovePlace,
    },
  ],
  hatPom: [
    { outline: pom, paint: 'second' },
    {
      outline: dome,
      paint: 'main',
      shapes: [
        ['second', 'M50 148H270V166H50Z'],
        ['light', 'M50 174H270V181H50Z'],
      ],
    },
    { outline: brim, paint: 'main', shapes: [['shade', ribs]] },
  ],
  hatPlain: [
    { outline: dome, paint: 'main', shapes: [['shade', 'M50 186H270V214H50Z']] },
    {
      outline: brim,
      paint: 'main',
      shapes: [
        ['shade', ribs],
        [
          'second',
          'M190 216H236C239 216 241 218 241 221V247C241 250 239 252 236 252H190C187 252 185 250 185 247V221C185 218 187 216 190 216Z',
        ],
      ],
    },
  ],
  hatFlaps: [
    {
      outline:
        'M70 176H122V262C122 284 110 296 97 296C82 296 70 282 70 262ZM198 176H250V262C250 282 238 296 223 296C210 296 198 284 198 262Z',
      paint: 'main',
      shapes: [['shade', 'M60 200H260V222H60Z']],
    },
    { outline: 'M66 204C66 122 102 76 160 76C218 76 254 122 254 204Z', paint: 'main' },
    {
      outline:
        'M72 144H248C258 144 264 150 264 160V196C264 206 258 212 248 212H72C62 212 56 206 56 196V160C56 150 62 144 72 144Z',
      paint: 'second',
      shapes: [['shade', 'M50 200H270V214H50Z']],
    },
  ],
} satisfies Record<string, readonly Part[]>;

/** What the second picture of a product shows, by the first letters of its drawing. */
const details = {
  board: '150 30 130 130',
  boot: '125 35 150 150',
  glove: '55 60 150 150',
  mitten: '55 60 150 150',
  hat: '45 110 160 160',
};

/** The whole product, or with `near` a part of it. The gray around it is the same as in the pictures of the server. */
export function drawGear({ drawing, main, second }: Look, near = false): string {
  const color = (paint: Paint) =>
    paint === 'main' ? main : paint === 'second' ? second : paints[paint];
  const parts: readonly Part[] = drawings[drawing];
  const drawn = parts.map(({ outline, paint, shapes = [], turn = 0, move = [0, 0] }, index) => {
    const inside = shapes.map(([one, path]) => `<path d="${path}" fill="${color(one)}"/>`);
    return (
      `<g transform="translate(${move.join(' ')}) rotate(${turn} 160 160)">` +
      // A mask and not a clip path, which would leave a thin line of the lower color at the edge
      `<mask id="m${index}"><path d="${outline}" fill="#fff"/></mask>` +
      `<g mask="url(#m${index})"><path d="${outline}" fill="${color(paint)}"/>${inside.join('')}</g></g>`
    );
  });
  const detail = Object.entries(details).find(([start]) => drawing.startsWith(start))?.[1];
  const svg =
    `<svg xmlns="http://www.w3.org/2000/svg" viewBox="${near ? detail : '-14 -14 348 348'}">` +
    `<path d="M-20-20H340V340H-20Z" fill="#ebeae8"/>${drawn.join('')}</svg>`;
  return `data:image/svg+xml,${encodeURIComponent(svg)}`;
}
