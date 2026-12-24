/**
 * Public address of the site, e.g. 'https://example.com' (no trailing slash).
 * Set it once the hosting address is known: it turns on canonical URLs, social cards and the sitemap.
 */
export const siteUrl: string | undefined = undefined;

export const siteName = 'StatWarp';
export const repoUrl = 'https://github.com/yaplex/statwarp';
export const releasesUrl = `${repoUrl}/releases`;
/** Always the newest release; GitHub redirects to the file. */
export const downloadUrl = `${releasesUrl}/latest/download/StatWarp.exe`;

export const navigation = [
  { label: 'Download', href: '/download/' },
  { label: 'How to use', href: '/how-to-use/' },
  { label: 'FAQ', href: '/faq/' },
  { label: 'Disclaimer', href: '/disclaimer/' },
];
