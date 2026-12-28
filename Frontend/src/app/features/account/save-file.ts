/** Lets the browser save a file that is already in the memory of the page, as if a link to it had been pressed. */
export function saveFile({ name, content }: { name: string; content: Blob }): void {
  const url = URL.createObjectURL(content);
  const link = document.createElement('a');
  link.href = url;
  link.download = name;
  link.click();
  // Not at once: a browser may start to read the file only after this function has ended.
  setTimeout(() => URL.revokeObjectURL(url), 60_000);
}
