<script lang="ts">
  // A card's animation playing where its picture would be (BorderPreview); the still shows until the first frame is there.
  import { playAnimation } from '../lib/cardAnimation';
  import { cardFit } from '../lib/cardLooks';

  let { still, anim }: { still: string; anim: string } = $props();
  let canvas = $state<HTMLCanvasElement>();
  let ready = $state(false);
  let crop = $state(false); // as BorderPreview shows a still of that shape

  $effect(() => {
    const el = canvas;
    if (!el) return;
    ready = false;
    return playAnimation(anim, (frame) => {
      if (el.width !== frame.width || el.height !== frame.height) {
        el.width = frame.width; el.height = frame.height;
        crop = cardFit(frame.width / frame.height) === 'crop';
      }
      const ctx = el.getContext('2d')!;
      ctx.clearRect(0, 0, el.width, el.height);
      ctx.drawImage(frame, 0, 0);
      ready = true;
    });
  });
</script>

{#if !ready}<img src={still} alt="" class:crop />{/if}
<canvas bind:this={canvas} class:crop class:hidden={!ready}></canvas>

<style>
  img, canvas { display: block; width: 100%; height: 100%; object-fit: fill; }
  .crop { object-fit: cover; }
  .hidden { display: none; }
</style>
