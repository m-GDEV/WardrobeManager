import { Pressable, StyleSheet, Text, View, type KeyDownEvent } from 'react-native';
import { isWeb } from '@/server/session';
import { useTheme } from './theme';

// In a browser, the space bar should pick a choice. React Native only does that for buttons.
export const pickWithSpace = isWeb && {
  onKeyDown: (event: KeyDownEvent) => {
    if (event.nativeEvent.key !== ' ') return;
    event.preventDefault();
    (event.target as unknown as HTMLElement).click();
  },
};

type Option<T extends string> = { id: T; label: string; hex?: string };

type Props<T extends string> = {
  label: string;
  options: Option<T>[];
  chosen: readonly T[];
  onChange: (chosen: T[]) => void;
  /** Any number of them. Otherwise it's one at a time. */
  many?: boolean;
  /** Pressing the chosen one again clears it. */
  optional?: boolean;
  /** Shows a plus at the end, for something that isn't in the list yet. */
  add?: { label: string; onPress: () => void };
  /** For a row that scrolls sideways. */
  inOneRow?: boolean;
};

/** Buttons to choose from, next to each other. A colour shows a dot. */
export function Choices<T extends string>({ label, options, chosen, onChange, many, optional, add, inOneRow }: Props<T>) {
  const t = useTheme();
  const press = (id: T) => {
    if (many) onChange(chosen.includes(id) ? chosen.filter((other) => other !== id) : [...chosen, id]);
    else if (!chosen.includes(id)) onChange([id]);
    else if (optional) onChange([]);
  };
  return (
    <View role={many ? 'group' : 'radiogroup'} aria-label={label} style={[styles.choices, inOneRow && { flexWrap: 'nowrap' }]} {...pickWithSpace}>
      {options.map(({ id, label: name, hex }) => {
        const isChosen = chosen.includes(id);
        return (
          <Pressable
            key={id}
            role={many ? 'checkbox' : 'radio'}
            aria-checked={isChosen}
            onPress={() => press(id)}
            style={[styles.choice, { borderColor: isChosen ? t.accent : t.fieldLine, backgroundColor: isChosen ? t.accent : 'transparent' }]}>
            {hex && <Dot hex={hex} />}
            <Text style={{ color: isChosen ? t.onAccent : t.text, fontSize: 15 }}>{name}</Text>
          </Pressable>
        );
      })}
      {add && (
        <Pressable role="button" aria-label={add.label} onPress={add.onPress} style={[styles.choice, styles.add, { borderColor: t.accent }]}>
          <Text style={{ color: t.accent, fontSize: 22, lineHeight: 22 }}>+</Text>
        </Pressable>
      )}
    </View>
  );
}

export function Dot({ hex, size = 18 }: { hex: string; size?: number }) {
  const t = useTheme();
  return <View style={{ width: size, height: size, borderRadius: size / 2, borderWidth: 1, borderColor: t.fieldLine, backgroundColor: hex }} />;
}

const styles = StyleSheet.create({
  choices: { flexDirection: 'row', flexWrap: 'wrap', gap: 10 },
  choice: { flexDirection: 'row', alignItems: 'center', gap: 8, borderWidth: 1, paddingHorizontal: 14, paddingVertical: 11 },
  add: { borderStyle: 'dashed', paddingHorizontal: 16 },
});

/** Something that is on or off. */
export function Switch({ label, hint, isOn, onChange, disabled }: { label: string; hint?: string; isOn: boolean; onChange: (isOn: boolean) => void; disabled?: boolean }) {
  const t = useTheme();
  return (
    <View {...pickWithSpace}>
      <Pressable role="switch" aria-checked={isOn} aria-label={label} disabled={disabled} onPress={() => onChange(!isOn)} style={switchStyles.row}>
        <View style={{ flex: 1, gap: 2 }}>
          <Text style={{ color: t.text, fontSize: 16 }}>{label}</Text>
          {!!hint && <Text style={{ color: t.quiet, fontSize: 14, lineHeight: 20 }}>{hint}</Text>}
        </View>
        <View style={[switchStyles.track, { borderColor: isOn ? t.accent : t.fieldLine, backgroundColor: isOn ? t.accent : 'transparent', alignItems: isOn ? 'flex-end' : 'flex-start' }]}>
          <View style={[switchStyles.knob, { backgroundColor: isOn ? t.onAccent : t.fieldLine }]} />
        </View>
      </Pressable>
    </View>
  );
}

const switchStyles = StyleSheet.create({
  row: { flexDirection: 'row', alignItems: 'center', gap: 16, minHeight: 48 },
  track: { width: 46, height: 26, borderWidth: 1, padding: 4 },
  knob: { width: 16, height: 16 },
});
