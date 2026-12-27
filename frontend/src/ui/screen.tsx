import { useFocusEffect, useRouter, type Href } from 'expo-router';
import { useCallback, type PropsWithChildren, type ReactElement } from 'react';
import { KeyboardAvoidingView, Platform, Pressable, ScrollView, StyleSheet, Text, View, type RefreshControlProps, type ViewStyle } from 'react-native';
import { useSafeAreaInsets } from 'react-native-safe-area-context';
import { Icon } from './drawings';
import { BAR_HEIGHT, BAR_MARGIN, BAR_RAISE, useIsWide } from './layout';
import { headingFont, useTheme } from './theme';

type Props = PropsWithChildren<{
  title: string;
  bar?: ReactElement | false;
  /** Sits next to the title. */
  action?: ReactElement | false;
  /** For pages that open from another one. It's where Back goes when there is nothing to go back to, for example after a reload. */
  back?: Href;
  refreshControl?: ReactElement<RefreshControlProps>;
  /** Stays in place below the page while it scrolls. */
  footer?: ReactElement | false;
  /** Sits on the right of the page and scrolls by itself. */
  side?: ReactElement | false;
}>;

/** Every page behind the login: a big title on top, and room for a bar above it. */
export function Screen({ title, bar, action, back, refreshControl, footer, side, children }: Props) {
  const router = useRouter();
  const t = useTheme();
  const isWide = useIsWide();
  const { top, bottom } = useSafeAreaInsets();
  useFocusEffect(useCallback(() => { if (Platform.OS === 'web') document.title = `${title} - Wardrobe Manager`; }, [title]));
  // Pages that open from another one have no tab bar.
  const hasBar = !isWide && !back;
  const page = (
    // Without this, the phone's keyboard covers the field the user is typing in.
    <KeyboardAvoidingView role="main" behavior="padding" style={{ flex: 1, backgroundColor: t.page, paddingTop: top }}>
      {bar}
      <ScrollView contentContainerStyle={[styles.content, isWide && styles.wide, isWide && !!back && styles.centred, hasBar && { paddingBottom: BAR_HEIGHT + BAR_RAISE + BAR_MARGIN + bottom + 10 }]}
        style={hasBar && swipesSideways} refreshControl={refreshControl} keyboardShouldPersistTaps="handled">
        {back && (
          <Pressable role="button" onPress={() => (router.canGoBack() ? router.back() : router.replace(back))} style={styles.back}>
            <Icon name="back" colour={t.accent} />
            <Text style={{ color: t.accent, fontSize: 16 }}>Back</Text>
          </Pressable>
        )}
        <View style={styles.top}>
          <Text role="heading" aria-level={1} style={{ fontFamily: headingFont, fontSize: isWide ? 48 : 40, color: t.text, flexShrink: 1 }}>{title}</Text>
          {action}
        </View>
        {children}
      </ScrollView>
      {footer && <View style={[styles.footer, { borderColor: t.line, paddingBottom: 14 + (back ? bottom : 0) }]}>{footer}</View>}
    </KeyboardAvoidingView>
  );
  // Always in the same place, so the page doesn't lose its scroll position when something appears beside it.
  return <View style={{ flex: 1, flexDirection: 'row', backgroundColor: t.page }}>{page}{side}</View>;
}

// Browsers would otherwise take the touch for scrolling, and swiping to another tab would stop.
const swipesSideways = Platform.OS === 'web' ? ({ touchAction: 'pan-y' } as ViewStyle) : undefined;

const styles = StyleSheet.create({
  content: { flexGrow: 1, padding: 20, gap: 20 },
  wide: { padding: 40, gap: 28, width: '100%', maxWidth: 1200 },
  footer: { borderTopWidth: 1, paddingHorizontal: 20, paddingTop: 14 },
  centred: { maxWidth: 760, alignSelf: 'center' },
  top: { flexDirection: 'row', justifyContent: 'space-between', alignItems: 'center' },
  back: { flexDirection: 'row', alignItems: 'center', alignSelf: 'flex-start', gap: 6, paddingVertical: 10, paddingRight: 12, marginVertical: -10, marginLeft: -6 },
});
