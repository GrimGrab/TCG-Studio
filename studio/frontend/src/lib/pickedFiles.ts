// Files the user chose in one of Studio's own dialogs (Go PickedFile), read by the page.
import { pickedFile } from './urls';

export async function openPicked(chosen: { id: string; name: string }[], progress?: (part: number) => void): Promise<File[]> {
  const files: File[] = [];
  for (const { id, name } of chosen) {
    const res = await fetch(pickedFile(id), { cache: 'no-store' });
    if (!res.ok) throw new Error(`${name} could not be opened.`);
    files.push(new File([await res.blob()], name));
    progress?.(files.length / chosen.length);
  }
  return files;
}
