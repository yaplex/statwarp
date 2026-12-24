/** Public address of the site (no trailing slash), used for canonical URLs, social cards and the sitemap. */
export const siteUrl: string | undefined = 'https://statwarp.com';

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
