import { Screen } from '@/ui/screen';
import { Empty } from '@/ui/states';

export default function Add() {
  return (
    <Screen title="Add">
      <Empty drawing="hanger" title="Coming next" text="You'll be able to add clothes from a photo here." />
    </Screen>
  );
}
