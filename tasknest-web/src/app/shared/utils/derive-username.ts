/**
 * Backend MentionParser.DeriveUsername() ile birebir aynı algoritma.
 * Türkçe karakterleri normalize eder, boşlukları kaldırır.
 */
export function deriveUsername(firstName: string, lastName: string): string {
  const normalize = (s: string) =>
    s
      .toLowerCase()
      .replace(/ı/g, 'i')
      .replace(/İ/g, 'i')
      .replace(/ş/g, 's')
      .replace(/Ş/g, 's')
      .replace(/ğ/g, 'g')
      .replace(/Ğ/g, 'g')
      .replace(/ç/g, 'c')
      .replace(/Ç/g, 'c')
      .replace(/ö/g, 'o')
      .replace(/Ö/g, 'o')
      .replace(/ü/g, 'u')
      .replace(/Ü/g, 'u')
      .replace(/[^a-z0-9]/g, '');

  return `${normalize(firstName)}.${normalize(lastName)}`;
}
