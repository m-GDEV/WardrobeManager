import { useEffect, useRef, useState, type ComponentRef } from 'react';
import { Platform, Pressable, ScrollView, StyleSheet, Text, View, type ViewStyle } from 'react-native';
import { cleanFilters, describeFilters, filterItems, forOutfit, isFiltering, type Filters } from '@/filters';
import { addRow, kindFinder, kindName, kinds, MAX_ROWS, optionsFor, type Kind, type Row } from '@/outfits';
import type { AllLists, ItemSummary } from '@/server/api/types.gen';
import { canShuffle, shuffleRows } from '@/shuffle';
import { Choices } from './choices';
import { Icon } from './drawings';
import { FilterBar, keepFilters, readFilters } from './filterBar';
import { Button } from './form';
import { ItemPicture, labelOf } from './itemPicture';
import { useTheme } from './theme';
import { missText, useTogether } from './useShuffle';

const WIDTH = 136;
const GAP = 10;
const STEP = WIDTH + GAP;

// Browsers stop at a photo by themselves when these are set. React Native doesn't know them.
const snapRow = Platform.OS === 'web' ? ({ scrollSnapType: 'x mandatory' } as ViewStyle) : undefined;
const snapPhoto = Platform.OS === 'web' ? ({ scrollSnapAlign: 'center' } as ViewStyle) : undefined;

type Props = {
  closet: ItemSummary[];
  lists: AllLists;
  /** The items the outfit had before. Some may be deleted by now. */
  before: ItemSummary[];
  rows: Row[];
  onChange: (rows: Row[]) => void;
  /** The key of a row that's part of the outfit but shows somewhere else. It never changes. */
  pinned?: string;
};

/** One row for each piece of the outfit, from head to toe. Swiping a row changes that piece. */
export function OutfitRows({ closet, lists, before, rows, onChange, pinned }: Props) {
  const t = useTheme();
  const [chosenFilters, setChosenFilters] = useState<Partial<Filters>>(() => readFilters('outfit'));
  const [isFilterOpen, setIsFilterOpen] = useState(false);
  const [isAdding, setIsAdding] = useState(false);
  const [locked, setLocked] = useState<string[]>([]);
  const [note, setNote] = useState('');
  const together = useTogether();
  const filters = forOutfit({ ...cleanFilters(chosenFilters, lists), text: chosenFilters.text ?? '' });
  const found = filterItems(closet, lists, filters);
  const known = [...closet, ...before];
  const kindOf = kindFinder(lists);
  const left = new Set(closet.filter((item) => !rows.some(({ itemId }) => itemId === item.id)).map(kindOf));
  const add = (kind: Kind) => {
    // Something that fits the filters if there is any, otherwise anything of that kind.
    const next = addRow(rows, kind, found, lists);
    onChange(next === rows ? addRow(rows, kind, closet, lists) : next);
    setIsAdding(false);
  };
  const shuffle = () => {
    const next = shuffleRows(rows, pinned ? [...locked, pinned] : locked, { closet, found, lists, together });
    setNote(missText(next));
    onChange(next.rows);
  };

  return (
    <View style={{ gap: 18 }}>
      {canShuffle({ closet, lists }) && (
        <View style={{ gap: 10 }}>
          <Button quiet label="Shuffle" onPress={shuffle} />
          {!!note && <Text role="status" style={{ color: t.text, fontSize: 15, lineHeight: 22 }}>{note}</Text>}
        </View>
      )}
      <Pressable role="button" aria-expanded={isFilterOpen} onPress={() => setIsFilterOpen(!isFilterOpen)} style={styles.link}>
        <Text style={{ color: t.accent, fontSize: 15 }}>{isFilterOpen ? 'Hide the filters' : isFiltering(filters) ? `Filters: ${describeFilters(filters, lists)}` : 'Filter the clothes'}</Text>
      </Pressable>
      {isFilterOpen && <FilterBar items={closet} lists={lists} found={found.length} filters={filters} forOutfit onChange={(next) => { setChosenFilters(next); keepFilters('outfit', next); }} />}

      {rows.filter(({ key }) => key !== pinned).map((row) => (
        <RowOfClothes
          key={row.key}
          row={row}
          options={optionsFor(row, rows, found, known, lists)}
          onChoose={(itemId) => onChange(rows.map((other) => (other.key === row.key ? { ...other, itemId } : other)))}
          isLocked={locked.includes(row.key)}
          onLock={() => setLocked((now) => (now.includes(row.key) ? now.filter((key) => key !== row.key) : [...now, row.key]))}
          onRemove={() => onChange(rows.filter((other) => other.key !== row.key))}
        />
      ))}

      {left.size > 0 && rows.length < MAX_ROWS && (isAdding ? (
        <View style={{ gap: 10 }}>
          <Text style={{ color: t.text, fontSize: 16 }}>What do you want to add?</Text>
          <Choices optional label="Add" options={kinds.filter((kind) => left.has(kind)).map((id) => ({ id, label: kindName(id) }))} chosen={[]} onChange={([kind]) => { if (kind) add(kind); }} />
        </View>
      ) : (
        <Pressable role="button" onPress={() => setIsAdding(true)} style={[styles.add, { borderColor: t.fieldLine }]}>
          <Icon name="add" colour={t.accent} />
          <Text style={{ color: t.accent, fontSize: 16 }}>Add a piece</Text>
        </Pressable>
      ))}
    </View>
  );
}

function RowOfClothes({ row, options, isLocked, onChoose, onLock, onRemove }: { row: Row; options: ItemSummary[]; isLocked: boolean; onChoose: (itemId: string) => void; onLock: () => void; onRemove: () => void }) {
  const t = useTheme();
  const scroll = useRef<ComponentRef<typeof ScrollView>>(null);
  const [width, setWidth] = useState(0);
  const settled = useRef<ReturnType<typeof setTimeout>>(undefined);
  /** Where the row is, or where it's going. */
  const place = useRef(-1);
  const index = Math.max(0, options.findIndex(({ id }) => id === row.itemId));
  const chosen = options[index];
  const name = kindName(row.kind);

  useEffect(() => () => clearTimeout(settled.current), []);
  useEffect(() => {
    if (width === 0 || place.current === index) return;
    scroll.current?.scrollTo({ x: index * STEP, animated: place.current >= 0 });
    place.current = index;
  }, [index, width]);

  const stopped = (x: number) => {
    const next = Math.min(options.length - 1, Math.max(0, Math.round(x / STEP)));
    const item = options[next];
    if (!item || item.id === row.itemId) return;
    place.current = next;
    onChoose(item.id);
  };
  const go = (to: number) => { const item = options[to]; if (item) onChoose(item.id); };

  return (
    <View role="group" aria-label={name} style={{ gap: 8 }}>
      <View style={styles.head}>
        <Text style={{ color: t.quiet, fontSize: 14, flex: 1 }} numberOfLines={1}>
          {name}{chosen?.name ? ` · ${chosen.name}` : ''}
        </Text>
        <Arrow name="back" label={`Previous: ${name}`} disabled={index === 0} onPress={() => go(index - 1)} />
        <Arrow name="open" label={`Next: ${name}`} disabled={index >= options.length - 1} onPress={() => go(index + 1)} />
        <Pressable role="button" aria-label={`Keep when shuffling: ${name}`} aria-pressed={isLocked} onPress={onLock} style={styles.icon}>
          <Icon name={isLocked ? 'lock' : 'unlock'} colour={isLocked ? t.accent : t.quiet} filled={isLocked} />
        </Pressable>
        <Pressable role="button" aria-label={`Leave out: ${name}`} onPress={onRemove} style={styles.icon}><Icon name="close" colour={t.quiet} /></Pressable>
      </View>
      <ScrollView
        ref={scroll}
        horizontal
        showsHorizontalScrollIndicator={false}
        snapToInterval={STEP}
        decelerationRate="fast"
        scrollEventThrottle={32}
        onLayout={(event) => setWidth(event.nativeEvent.layout.width)}
        onScroll={(event) => {
          const { x } = event.nativeEvent.contentOffset;
          clearTimeout(settled.current);
          settled.current = setTimeout(() => stopped(x), 140);
        }}
        style={[styles.row, snapRow]}
        contentContainerStyle={{ gap: GAP, paddingHorizontal: Math.max(0, (width - WIDTH) / 2) }}>
        {options.map((item, i) => (
          <Pressable
            key={item.id}
            role="button"
            aria-label={labelOf(item)}
            aria-pressed={i === index}
            // Tab goes to the arrows, so it doesn't have to pass every item.
            tabIndex={-1}
            onPress={() => go(i)}
            style={[{ width: WIDTH, height: WIDTH * 1.25, opacity: i === index ? 1 : 0.45, backgroundColor: t.placeholder }, snapPhoto]}>
            {Math.abs(i - index) <= 5 && <ItemPicture item={item} width={WIDTH} label="" />}
          </Pressable>
        ))}
      </ScrollView>
      {chosen?.deletedAt && <Text style={{ color: t.text, fontSize: 15 }}>{'This one is in Recently deleted. Swipe to swap it.'}</Text>}
    </View>
  );
}

function Arrow({ name, label, disabled, onPress }: { name: 'back' | 'open'; label: string; disabled: boolean; onPress: () => void }) {
  const t = useTheme();
  return (
    <Pressable role="button" aria-label={label} disabled={disabled} onPress={onPress} style={[styles.icon, { opacity: disabled ? 0.3 : 1 }]}>
      <Icon name={name} colour={t.accent} />
    </Pressable>
  );
}

const styles = StyleSheet.create({
  link: { alignSelf: 'flex-start', paddingVertical: 8, marginVertical: -8 },
  add: { flexDirection: 'row', alignItems: 'center', justifyContent: 'center', gap: 8, borderWidth: 1, borderStyle: 'dashed', minHeight: 50 },
  head: { flexDirection: 'row', alignItems: 'center' },
  icon: { padding: 9 },
  // Runs to the edges of the screen, so it's clear that there is more.
  row: { marginHorizontal: -20 },
});
