import { useWindowDimensions } from 'react-native';

/** Wide enough for the menu on the left. Narrower screens get the tabs at the bottom. */
export const useIsWide = () => useWindowDimensions().width >= 900;

export const SIDE_WIDTH = 400;

/** Room for the menu, the closet and one item beside it. */
export const useHasSide = () => useWindowDimensions().width >= 1200;

/** The tab bar on a phone floats above the page. Its Add button sticks out at the top. */
export const BAR_HEIGHT = 68;
export const BAR_RAISE = 24;
export const BAR_MARGIN = 14;
