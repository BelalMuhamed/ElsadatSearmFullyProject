/** Arabic vowel marks and the tatweel, which people leave out when they search. */
const marks = /[\u064B-\u0652\u0640]/g;

/**
 * A text as the search boxes compare it: one case, no vowel marks, and the letters people mix up
 * made one («إدارة» is found by «اداره»).
 */
export function foldText(text: string): string {
  return text.toLowerCase().replace(marks, '').replace(/[أإآٱ]/g, 'ا').replace(/ى/g, 'ي').replace(/ة/g, 'ه').trim();
}
