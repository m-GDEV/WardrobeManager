import { useRouter } from 'expo-router';
import { useState } from 'react';
import { Pressable, StyleSheet, Text, View, useWindowDimensions } from 'react-native';
import Animated from 'react-native-reanimated';
import { nameOfDay, type Day } from '@/days';
import { chosenIn } from '@/lists';
import type { AllLists, ItemDetails, PhotoSummary } from '@/server/api/types.gen';
import { server } from '@/server/session';
import { failedOf, useLoad, useReloadWhile } from '@/server/useLoad';
import { useToday } from '@/server/useToday';
import { Dot } from './choices';
import { Icon } from './drawings';
import { Button, Problem, useSubmit } from './form';
import { useIsWide } from './layout';
import { Matches } from './matches';
import { usePop } from './motion';
import { Photo } from './photo';
import { useTheme } from './theme';
import { uploads, useUploads } from '@/uploads';
import { choosePhotos } from '@/uploads/device';

/** Everything a page or a panel needs to show one item. */
export function useItem(id: string) {
  const { added } = useUploads();
  const today = useToday();
  const { data: item, problem, load } = useLoad<ItemDetails>(`/api/items/${id}?today=${today}`, added);
  const allLists = useLoad<AllLists>('/api/lists');
  const { data: lists } = allLists;
  const { failed, retry } = failedOf({ data: item, problem, load }, allLists);
  useReloadWhile(!!item?.photos.some((photo) => photo.background === 'pending'), load);
  const type = lists?.categories.find((category) => category.id === item?.categoryId)?.name;
  return { item, lists, problem, load, failed, retry, title: item && lists ? (item.name ?? type ?? 'No name yet') : ' ' };
}

type Props = {
  item: ItemDetails;
  lists: AllLists;
  title: string;
  load: () => Promise<void>;
  /** The item moved to Recently deleted. */
  deleted: () => void;
  /** How wide the photo is, when there's less room than a page has. Everything else goes below it. */
  width?: number;
};

export function ItemView({ item, lists, title, load, deleted, width }: Props) {
  const today = useToday();
  const isSideBySide = useIsWide() && !width;
  return (
    <View style={{ gap: isSideBySide ? 40 : 24, flexDirection: isSideBySide ? 'row' : 'column', maxWidth: isSideBySide ? 760 : 480, width: '100%' }}>
      <Photos item={item} label={title} width={width} changed={load} />
      <View style={{ flex: isSideBySide ? 1 : undefined, gap: 24 }}>
        <Details item={item} lists={lists} type={lists.categories.find(({ id }) => id === item.categoryId)?.name} today={today} />
        {!item.deletedAt && <Matches itemId={item.id} lists={lists} />}
        {item.deletedAt ? <DeletedActions item={item} changed={load} /> : <Actions item={item} deleted={deleted} isBeside={!!width} />}
      </View>
    </View>
  );
}

export function Favourite({ item, changed }: { item: ItemDetails; changed?: () => void }) {
  const t = useTheme();
  // Shows the change right away, and takes it back if the server says no.
  const [isFavourite, setIsFavourite] = useState(item.isFavourite);
  const { style, pop } = usePop();
  const { submit } = useSubmit(async () => {
    const next = !isFavourite;
    if (next) pop();
    setIsFavourite(next);
    try {
      await server.put(`/api/items/${item.id}/favourite`, { isFavourite: next });
      changed?.();
    } catch (error) {
      setIsFavourite(!next);
      throw error;
    }
  });
  return (
    <Pressable role="button" aria-label="Favourite" aria-pressed={isFavourite} onPress={submit} style={[styles.icon, { borderColor: t.accent, backgroundColor: isFavourite ? t.accent : 'transparent' }]}>
      <Animated.View style={style}><Icon name="heart" size={30} colour={isFavourite ? t.onAccent : t.accent} filled={isFavourite} /></Animated.View>
    </Pressable>
  );
}

function Photos({ item, label, width: room, changed }: { item: ItemDetails; label: string; width?: number; changed: () => Promise<void> }) {
  const t = useTheme();
  const { width } = useWindowDimensions();
  const isWide = useIsWide();
  const [chosen, setChosen] = useState('');
  const shown = item.photos.find((photo) => photo.id === chosen) ?? item.photos[0];
  const { uploads: all } = useUploads();
  const waiting = all.filter((upload) => upload.itemId === item.id);
  const add = useSubmit(async () => uploads.add((await choosePhotos()).map((upload) => ({ ...upload, itemId: item.id }))));
  const makeMain = useSubmit(async () => {
    const others = item.photos.filter((photo) => photo !== shown);
    await server.put(`/api/items/${item.id}/photos`, { photoIds: [shown, ...others].map((photo) => photo!.id) });
    await changed();
  });
  if (!shown) return null;

  const size = room ?? Math.min(isWide ? 340 : width - 40, 480);
  const problem = add.problem || makeMain.problem;
  return (
    <View style={{ gap: 12, width: size }}>
      <Photo key={shown.id} id={shown.id} size="large" width={size} label={label} whole cutOut={shown.background === 'done'} />
      {item.photos.length > 1 && (
        <View role="group" aria-label="Photos" style={styles.row}>
          {item.photos.map((photo, i) => (
            <Pressable
              key={photo.id}
              role="button"
              aria-label={i === 0 ? 'Main photo' : `Photo ${i + 1}`}
              aria-pressed={photo === shown}
              onPress={() => setChosen(photo.id)}
              style={{ borderWidth: 2, borderColor: photo === shown ? t.accent : 'transparent' }}>
              <Photo id={photo.id} size="small" width={52} label="" cutOut={photo.background === 'done'} />
            </Pressable>
          ))}
        </View>
      )}
      {waiting.map((upload) => (upload.problem
        ? (
          <View key={upload.id} style={{ gap: 4 }}>
            <Problem>{`${upload.name}: ${upload.problem}`}</Problem>
            <View style={styles.row}>
              {upload.isDuplicate && <Small label="Add anyway" onPress={() => uploads.addAnyway(upload)} />}
              <Small label={upload.isDuplicate ? 'Skip' : 'OK'} onPress={() => uploads.remove(upload)} />
            </View>
          </View>
        )
        : <Text key={upload.id} role="status" style={{ color: t.quiet, fontSize: 15 }}>Adding {upload.name}</Text>))}
      <Problem>{problem}</Problem>
      {!item.deletedAt && (
        <View style={styles.row}>
          <Small label="Add photos" onPress={add.submit} />
          <BackgroundButton photo={shown} changed={changed} />
          {shown !== item.photos[0] && <Small label="Make this the main photo" onPress={makeMain.submit} />}
          {item.photos.length > 1 && <RemovePhoto key={shown.id} photo={shown} changed={changed} />}
        </View>
      )}
    </View>
  );
}

function BackgroundButton({ photo, changed }: { photo: PhotoSummary; changed: () => Promise<void> }) {
  const t = useTheme();
  const isDone = photo.background === 'done';
  const { problem, submit } = useSubmit(async () => {
    await server.put(`/api/photos/${photo.id}/background`, { isRemoved: !isDone });
    await changed();
  });
  if (photo.background === 'pending') return <Text role="status" style={[styles.small, { color: t.quiet, fontSize: 15 }]}>Removing the background</Text>;
  return (
    <>
      {photo.background === 'failed' && <Text role="status" style={[styles.small, { color: t.quiet, fontSize: 15 }]}>{"The background couldn't be removed."}</Text>}
      <Small label={isDone ? 'Bring the background back' : photo.background === 'failed' ? 'Try again' : 'Remove the background'} onPress={submit} />
      <Problem>{problem}</Problem>
    </>
  );
}

/** Asks first, because a removed photo is gone. */
function RemovePhoto({ photo, changed }: { photo: PhotoSummary; changed: () => Promise<void> }) {
  const [isAsking, setIsAsking] = useState(false);
  const { problem, submit } = useSubmit(async () => { await server.remove(`/api/photos/${photo.id}`); await changed(); });
  if (!isAsking) return <Small label="Remove this photo" onPress={() => setIsAsking(true)} />;
  return (
    <>
      <Small label="Yes, remove it forever" onPress={submit} />
      <Small label="Keep it" onPress={() => setIsAsking(false)} />
      <Problem>{problem}</Problem>
    </>
  );
}

function Small({ label, onPress }: { label: string; onPress: () => void }) {
  const t = useTheme();
  return <Pressable role="button" onPress={onPress} style={({ pressed }) => [styles.action, { borderColor: t.accent, opacity: pressed ? 0.6 : 1 }]}><Text style={{ color: t.accent, fontSize: 15 }}>{label}</Text></Pressable>;
}

function Details({ item, lists, type, today }: { today: Day; item: ItemDetails; lists: AllLists; type?: string }) {
  const t = useTheme();
  const colours = chosenIn(lists.colours, item.colourIds);
  const seasons = chosenIn(lists.seasons, item.seasonIds);
  const rows = [
    { label: 'Type', value: type },
    { label: 'Size', value: item.size },
    { label: 'Seasons', value: seasons.map((season) => season.name).join(', ') },
    { label: 'Notes', value: item.notes },
    { label: 'Worn', value: wornText(item, today) },
    { label: 'Added', value: new Date(item.createdAt).toLocaleDateString(undefined, { day: 'numeric', month: 'long', year: 'numeric' }) },
  ];
  return (
    <View>
      {colours.length > 0 && (
        <View style={[styles.detail, { borderColor: t.line }]}>
          <Text style={[styles.label, { color: t.quiet }]}>{colours.length === 1 ? 'Colour' : 'Colours'}</Text>
          <View style={[styles.row, { flex: 1, columnGap: 16 }]}>
            {colours.map(({ id, name, hex }) => (
              <View key={id} style={styles.colour}><Dot hex={hex} /><Text style={{ color: t.text, fontSize: 16 }}>{name}</Text></View>
            ))}
          </View>
        </View>
      )}
      {rows.filter((row) => row.value).map(({ label, value }) => (
        <View key={label} style={[styles.detail, { borderColor: t.line }]}>
          <Text style={[styles.label, { color: t.quiet }]}>{label}</Text>
          <Text style={{ color: t.text, fontSize: 16, lineHeight: 24, flex: 1 }}>{value}</Text>
        </View>
      ))}
    </View>
  );
}

const wornText = ({ timesWorn, lastWorn }: ItemDetails, today: Day) =>
  (lastWorn ? `${timesWorn === 1 ? 'Once' : `${timesWorn} times`}, last ${nameOfDay(lastWorn, today).replace('Yesterday', 'yesterday')}` : 'Not yet');

function Actions({ item, deleted, isBeside }: { item: ItemDetails; deleted: () => void; isBeside: boolean }) {
  const router = useRouter();
  const { busy, problem, submit } = useSubmit(async () => {
    await server.remove(`/api/items/${item.id}`);
    deleted();
  });
  return (
    <View style={{ gap: 12 }}>
      <Button label="Build an outfit with this" onPress={() => router.push(`/outfit/new?item=${item.id}`)} />
      <Button quiet label="Edit" onPress={() => router.push(isBeside ? `/item/${item.id}/edit?from=closet` : `/item/${item.id}/edit`)} />
      <Button quiet label="Delete" onPress={submit} disabled={busy} />
      <Problem>{problem}</Problem>
    </View>
  );
}

function DeletedActions({ item, changed }: { item: ItemDetails; changed: () => Promise<void> }) {
  const t = useTheme();
  const router = useRouter();
  const [isAsking, setIsAsking] = useState(false);
  const restore = useSubmit(async () => { await server.post(`/api/items/${item.id}/restore`); await changed(); });
  const deleteForever = useSubmit(async () => {
    await server.remove(`/api/items/${item.id}/forever`);
    router.dismissTo('/deleted');
  });
  const places = [
    item.outfits > 0 && (item.outfits === 1 ? 'one outfit' : `${item.outfits} outfits`),
    item.days > 0 && (item.days === 1 ? 'one day in your plan and history' : `${item.days} days in your plan and history`),
  ].filter(Boolean);
  const alsoGone = places.length === 0 ? '' : ` It also disappears from ${places.join(' and ')}.`;
  if (isAsking) {
    return (
      <View style={{ gap: 12 }}>
        <Text role="alert" style={{ color: t.text, fontSize: 16, lineHeight: 24 }}>{`This deletes the item and its original ${item.photos.length === 1 ? 'photo' : 'photos'}.${alsoGone} It can't be undone.`}</Text>
        <Button label="Delete forever" onPress={deleteForever.submit} disabled={deleteForever.busy} />
        <Button quiet label="Keep it" onPress={() => setIsAsking(false)} />
        <Problem>{deleteForever.problem}</Problem>
      </View>
    );
  }
  return (
    <View style={{ gap: 12 }}>
      <Text style={{ color: t.text, fontSize: 16, lineHeight: 24 }}>This item is in Recently deleted.</Text>
      <Button label="Restore" onPress={restore.submit} disabled={restore.busy} />
      <Button quiet label="Delete forever" onPress={() => setIsAsking(true)} />
      <Problem>{restore.problem}</Problem>
    </View>
  );
}

const styles = StyleSheet.create({
  icon: { padding: 9, borderWidth: 1 },
  row: { flexDirection: 'row', flexWrap: 'wrap', gap: 8 },
  small: { paddingVertical: 11, paddingRight: 12 },
  action: { borderWidth: 1, paddingVertical: 11, paddingHorizontal: 14 },
  detail: { flexDirection: 'row', gap: 12, borderBottomWidth: 1, paddingVertical: 12 },
  label: { width: 80, fontSize: 15, lineHeight: 24 },
  colour: { flexDirection: 'row', alignItems: 'center', gap: 8 },
});
