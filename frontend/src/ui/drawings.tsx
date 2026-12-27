import type { PropsWithChildren } from 'react';
import Svg, { Path } from 'react-native-svg';
import { useTheme } from './theme';

function Lines({ size, box, width, colour, fill = 'none', children }: PropsWithChildren<{ size: number; box: number; width: number; colour: string; fill?: string }>) {
  return (
    <Svg width={size} height={size} viewBox={`0 0 ${box} ${box}`} fill={fill} stroke={colour} strokeWidth={width} strokeLinecap="round" strokeLinejoin="round" aria-hidden>
      {children}
    </Svg>
  );
}

const drawings = {
  hanger: ['M60 40v-6c0-3 2-4.500 4.500-6.500A9 9 0 1 0 50 20', 'M60 40 16 72c-5 4-3 10 3 10h82c6 0 8-6 3-10L60 40Z'],
  washingLine: [
    'M6 26c36 9 72 9 108 0', 'M34 27v8M54 28v8', 'M34 35 20 45l7 11 7-4v36h20V52l7 4 7-11-14-10c-4 6-16 6-20 0Z',
    'M80 27v8M98 25v8', 'M78 34h22l4 54H92l-3-34-3 34H74l4-54Z',
  ],
  camera: ['M14 38h22l8-12h32l8 12h22v56H14V38Z', 'M60 82a19 19 0 1 0 0-38 19 19 0 0 0 0 38Z', 'M92 50h4'],
  bag: ['M26 42h68l6 62H20l6-62Z', 'M44 54V34a16 16 0 0 1 32 0v20'],
  outfit: ['M42 14 24 26l8 14 8-4v24h40V36l8 4 8-14-18-12c-5 8-31 8-36 0Z', 'M42 68h36l5 40H66l-6-28-6 28H37l5-40Z'],
};
export type DrawingName = keyof typeof drawings;

/** A line drawing for empty screens. */
export function Drawing({ name }: { name: DrawingName }) {
  const t = useTheme();
  return <Lines size={132} box={120} width={1.6} colour={t.accent}>{drawings[name].map((d) => <Path key={d} d={d} />)}</Lines>;
}

const icons = {
  today: ['M4 6h16v14H4zM4 10h16M8 3v4M16 3v4'],
  closet: ['M12 8.500V8c0-1 .7-1.300 1.400-1.900A2.200 2.200 0 1 0 9.900 4.500', 'M12 8.500 3 15.500c-1.200 1-.6 2.500 1 2.500h16c1.600 0 2.200-1.500 1-2.500L12 8.500Z'],
  add: ['M12 4v16M4 12h16'],
  outfits: ['M8.500 3.500 4 6.500l2 4 2-1V20h8V9.500l2 1 2-4-4.500-3c-1.500 2-5.500 2-7 0Z'],
  heart: ['M12 20 4.500 12.500a4.700 4.700 0 0 1 0-6.700 4.700 4.700 0 0 1 6.700 0l.8.8.8-.8a4.700 4.700 0 0 1 6.700 6.700L12 20Z'],
  search: ['M10.500 17a6.500 6.500 0 1 0 0-13 6.500 6.500 0 0 0 0 13ZM15.500 15.500 20 20'],
  open: ['M10 6l6 6-6 6'],
  lock: ['M6 11h12v9H6zM8.500 11V8a3.500 3.500 0 0 1 7 0v3'],
  unlock: ['M6 11h12v9H6zM8.500 11V8a3.500 3.500 0 0 1 6.800-1.200'],
  close: ['M6.500 6.500l11 11M17.500 6.500l-11 11'],
  back: ['M14 6l-6 6 6 6'],
  large: ['M3.500 4.500h7v15h-7zM13.500 4.500h7v15h-7z'],
  medium: ['M4 4h7v7H4zM13 4h7v7h-7zM4 13h7v7H4zM13 13h7v7h-7z'],
  small: ['M4 4h4v4H4zM10 4h4v4h-4zM16 4h4v4h-4zM4 10h4v4H4zM10 10h4v4h-4zM16 10h4v4h-4zM4 16h4v4H4zM10 16h4v4h-4zM16 16h4v4h-4z'],
  list: ['M4 6h16M4 12h16M4 18h16'],
  settings: ['M4 7h9M17 7h3M4 17h3M11 17h9', 'M15 9.200a2.200 2.200 0 1 0 0-4.400 2.200 2.200 0 0 0 0 4.400ZM9 19.200a2.200 2.200 0 1 0 0-4.400 2.200 2.200 0 0 0 0 4.400Z'],
};
export type IconName = keyof typeof icons;

export function Icon({ name, colour, filled, size = 24, width = 1.5 }: { name: IconName; colour: string; filled?: boolean; size?: number; /** Of the lines. */ width?: number }) {
  return <Lines size={size} box={24} width={width} colour={colour} fill={filled ? colour : 'none'}>{icons[name].map((d) => <Path key={d} d={d} />)}</Lines>;
}
