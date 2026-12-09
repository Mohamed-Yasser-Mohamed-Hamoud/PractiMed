# Imagery and video: audit and recommendation

Status: audit and proposal. Nothing built yet. Waiting on his answer for the video route.

## What is on the site now

Nine distinct photos, all in `frontend/practimed-web/public/images`:

- 1 hero photo (`hero_lab_training`, with 480/960 webp+jpg variants)
- 3 equipment photos (`equip_centrifuge`, `equip_chemistry_analyzer`, `equip_microscope`)
- 5 training photos (`training_hematology`, `training_microbiology`, `training_molecular`, and two more)
- placeholders: `facility_cover.svg`, `placeholder_facility.svg`, `placeholder_equipment.svg`,
  `placeholder_training.svg`, `placeholder_generic.svg`

The problem is not the quality of the photos, it is the count. The catalogue has 6 facilities,
3 equipment listings and 5 training listings drawing on those 9 photos, so the same lab bench shows
up under different names, and the demo facilities fall back to `facility_cover.svg`, which reads as
an empty grey block. The home page hero also reuses the same photo the demo facility uses as a cover.

## Images: what I would do

1. **Real facility photos first.** The only honest photo for a facility card is a photo of that
   facility. His own listings should upload real ones through the provider portal (the uploader is
   already built and works). That fixes the catalogue as he onboards, without me inventing anything.
2. **Distinct illustrative photos for the generic slots.** For the hero, the equipment category
   headers and the training cards, use different free-license photos (Unsplash / Pexels, no
   attribution required) instead of the same nine, one per slot. That is a day of curation, no cost.
3. **Stop the grey block.** Replace `facility_cover.svg` as the default cover with a branded
   fallback (logo mark on the brand tint) so a listing without a photo still looks intentional.
4. **Keep the sample badge.** Anything not real keeps the "بيانات تجريبية" badge; nothing gets a
   stock photo that pretends to be a real facility.

## Video: what the free host allows

The site runs on the MonsterASP Free plan (verified on their help site, 9 Dec 2026):

| Limit | Free plan |
| --- | --- |
| Disk space | 5 GB per website, cannot be increased |
| Traffic | "Limited" (no published number) |
| Database | up to 1 GB |
| Backups | none (Premium only) |
| AlwaysRunning | no (the site idles out) |

So a short clip is fine on disk: a 20-second 720p H.264 mp4 compressed to about 3 MB sits far inside
5 GB. The unknown is traffic, and that is the whole decision. There is no CDN in front of the site,
so every view of an autoplaying loop is served from his plan's allowance.

## The three routes, cheapest first

**A. Self-hosted short clip (free).** Two or three clips of 15-25 seconds, 720p, H.264 mp4 at
2-4 MB each, with a poster image, `preload="none"`, muted and looping, and click-to-play on the hero
instead of autoplay. Total weight around 10 MB. No new account, no branding, nothing to pay, and it
keeps working on the free plan. The catch is traffic: if the landing page gets real volume, the loop
is what eats the allowance.

**B. Cloudflare Stream ($5/month minimum).** Verified pricing: $5 per month per 1,000 minutes of
storage, plus $1 per 1,000 minutes delivered, egress included, adaptive quality, no branding. A
handful of short clips costs the $5 minimum and nothing else at his scale. This is the reliable route
if the free host's traffic becomes a problem, or if he wants longer or higher-quality video.

**C. YouTube unlisted embed (free, not recommended).** Unlimited and reliable, but it puts YouTube
chrome and cookies on a medical platform's landing page and looks less finished than the rest of the
site.

**Recommendation:** start with A, because it costs nothing and proves whether he even wants video on
the landing page. Move to B only if traffic on the free plan becomes an issue, or if the clips grow
past a few short loops. I would not use C on the landing page.

## What I need from him

1. Does he have video footage of a real lab or training session, or should the clip be illustrative?
2. Is a muted 15-20 second loop enough, or does he want something with sound and a play button?
3. If he has footage, does he want me to compress it and self-host it (route A), or go straight to
   Cloudflare Stream (route B, $5/month)?
