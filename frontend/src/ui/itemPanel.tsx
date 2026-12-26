import { Pressable, ScrollView, Text, View } from 'react-native';
import { Icon } from './drawings';
import { Favourite, ItemView, useItem } from './itemView';
import { SIDE_WIDTH } from './layout';
import { Failed, ProblemBar } from './states';
import { headingFont, useTheme } from './theme';

/** One item beside the closet. The closet has to know about changes, because it shows some of them too. */
export function ItemPanel({ id, close, changed }: { id: string; close: () => void; changed: () => void }) {
  const t = useTheme();
  const { item, lists, problem, load, failed, retry, title } = useItem(id);
  const reload = async () => { await load(); changed(); };
  return (
    <View role="complementary" aria-label="Selected item" style={{ width: SIDE_WIDTH, borderLeftWidth: 1, borderColor: t.line }}>
      {!!problem && !failed && <ProblemBar message={problem} retry={load} />}
      <ScrollView contentContainerStyle={{ padding: 24, gap: 20 }} keyboardShouldPersistTaps="handled">
        <View style={{ flexDirection: 'row', alignItems: 'center' }}>
          <Text role="heading" aria-level={2} style={{ fontFamily: headingFont, fontSize: 30, color: t.text, flex: 1 }}>{title}</Text>
          {!!item && !item.deletedAt && <Favourite key={String(item.isFavourite)} item={item} changed={changed} />}
          <Pressable role="button" aria-label="Close" onPress={close} style={{ padding: 12, marginRight: -12 }}><Icon name="close" colour={t.text} /></Pressable>
        </View>
        {!!failed && <Failed message={failed} retry={retry} />}
        {item && lists && <ItemView item={item} lists={lists} title={title} load={reload} deleted={() => { close(); changed(); }} width={SIDE_WIDTH - 49} />}
      </ScrollView>
    </View>
  );
}
