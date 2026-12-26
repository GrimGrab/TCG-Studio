<script lang="ts">
  // The one way to choose a card's art, a version at a time: a file dialog for pictures and animations alike. A still picture
  // is used right away; a GIF, animated picture, video or several pictures open the animation dialog. Either replaces what
  // the version had. Render it once and call choose() from the buttons.
  import { App, errText } from '../../lib/api';
  import { isMoving } from '../../lib/cardAnimation';
  import { setArt } from '../../lib/cardVersions';
  import { openPicked } from '../../lib/pickedFiles';
  import AnimationDialog from './AnimationDialog.svelte';

  let { project, card, imgBust = 0, notify }: {
    project: any; card: any; imgBust?: number; notify?: (t: string, k?: string) => void;
  } = $props();

  let making = $state.raw<{ card: any; version: string; files: File[] }>();

  /** version: '' or Base = the card's main art. */
  export async function choose(version = '') {
    const target = card; // the card the button was pressed on
    try {
      const chosen = await App.PickCardArt();
      if (!chosen?.length) return;
      const files = await openPicked(chosen);
      if (await isMoving(files)) making = { card: target, version, files };
      else setArt(target, version, { image: await App.AddPickedCardImage(project.id, chosen[0].id) });
    } catch (e) { notify?.(errText(e), 'error'); }
  }
</script>

{#if making}
  <AnimationDialog {project} card={making.card} version={making.version} chosen={making.files} {imgBust} {notify} onclose={() => (making = undefined)} />
{/if}
