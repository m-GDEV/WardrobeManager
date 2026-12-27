import { useRouter } from 'expo-router';
import { Tutorial } from '@/ui/tutorial';

/** To see it again, from Settings. */
export default function TutorialAgain() {
  const router = useRouter();
  return <Tutorial done={() => router.dismissTo('/settings')} />;
}
