import { useWindowDimensions } from 'react-native';

/** Wide enough for the menu on the left. Narrower screens get the tabs at the bottom. */
export const useIsWide = () => useWindowDimensions().width >= 900;

export const SIDE_WIDTH = 400;

/** Room for the menu, the closet and one item beside it. */
export const useHasSide = () => useWindowDimensions().width >= 1200;
