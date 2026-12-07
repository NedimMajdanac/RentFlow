function sanitize(name: string): string {
  return name.replace(/[\\/:*?"<>|\u0000-\u001f]/g, '_').trim().slice(0, 150);
}

export function fileNameFromDisposition(header: string | null): string | null {
  if (!header) return null;

  const encoded = /filename\*\s*=\s*UTF-8''([^;]+)/i.exec(header);
  if (encoded) {
    try {
      const name = sanitize(decodeURIComponent(encoded[1].trim()));
      if (name) return name;
    } catch {
    }
  }

  const plain = /filename\s*=\s*"?([^";]+)"?/i.exec(header);
  const name = plain ? sanitize(plain[1]) : '';
  return name || null;
}