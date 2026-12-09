import { DOCUMENT } from '@angular/common';
import { Injectable, inject, signal } from '@angular/core';
import { EN } from './i18n-dictionary';

export type Lang = 'ar' | 'en';

const STORAGE_KEY = 'practimed.lang';

/** Attributes the interface writes itself, so they follow the chosen language too. */
const ATTRS = ['placeholder', 'title', 'aria-label', 'alt'];

/**
 * Text the app builds from data rather than from a fixed string, so it cannot be a dictionary key.
 * Each rule turns a rendered Arabic sentence into its English form.
 */
const PATTERNS: Array<[RegExp, string]> = [
  [/^الصفحة\s+(\d+)$/, 'Page $1'],
  [/^صفحة\s+(\d+)\s+من\s+(\d+)$/, 'Page $1 of $2'],
  [/^عرض\s+(\d+)\s+من أصل\s+(\d+)\s+نتيجة$/, 'Showing $1 of $2 results'],
  [/^(\d+)\s+نتيجة$/, '$1 results'],
  [/^(\d+)\s*\/\s*٥$/, '$1 / 5'],
  [/^(\d{1,2}\/\d{1,2}\/\d{4})\s+إلى\s+(\d{1,2}\/\d{1,2}\/\d{4})$/, '$1 to $2'],
  [/^الإجمالي منذ البداية\s+(\d+)$/, 'Total since launch $1'],
  [/^(\d+)\s+تنتهي خلال ١٤ يوماً$/, '$1 expiring within 14 days'],
  [/^(\d+)\s+منشأة موقوفة$/, '$1 suspended facilities'],
  [/^(\d+)\s+منشأة$/, '$1 facilities'],
  [/^(\d+)\s+معتمدة$/, '$1 approved'],
  [/^الإجمالي\s+(\d+)$/, 'Total $1'],
  [/^عرض\s+(\d+)\s+من\s+(\d+)$/, 'Showing $1 of $2'],
  [/^تقييم\s+(\d+)\s+من\s+٥$/, 'Rating $1 of 5'],
  [/^متوسط التقييم\s+([\d.]+)\s+من\s+٥$/, 'Average rating $1 of 5'],
  [/^تقييمك للطالب:\s*(.+)$/, 'Your rating of the student: $1'],
  [/^تقييم\s+([\d.]+)\s+·\s+تعليق$/, 'Rating $1 · comment'],
  [/^المبلغ لا يطابق سعر الباقة: المطلوب (.+)$/, 'The amount does not match the plan price: expected $1'],
];

/**
 * Arabic and English interface.
 *
 * The Arabic copy is what the templates already contain, so English is applied by matching that
 * text against the dictionary when the page is shown in English. Anything the dictionary does not
 * know, such as a facility name, an article body or a comment someone typed, is left exactly as it
 * was written. Direction and language go on the html element so the whole layout flips.
 */
@Injectable({ providedIn: 'root' })
export class LanguageService {
  private readonly document = inject(DOCUMENT);
  private readonly langSignal = signal<Lang>(readStoredLang());
  readonly lang = this.langSignal.asReadonly();

  private observer: MutationObserver | null = null;
  private headObserver: MutationObserver | null = null;
  private readonly textRec = new WeakMap<Text, { orig: string; applied: string }>();
  private readonly attrRec = new WeakMap<Element, Map<string, { orig: string; applied: string }>>();
  private titleOrig: string | null = null;

  constructor() {
    this.applyDocument();
  }

  /**
   * Switching reloads the page: the Google sign-in button draws itself in the page language when
   * it loads, so a reload is what makes the whole page, that button included, come up in the
   * chosen language instead of half of it changing under the user.
   */
  toggle(): void {
    const next: Lang = this.lang() === 'ar' ? 'en' : 'ar';
    try {
      localStorage.setItem(STORAGE_KEY, next);
    } catch {
      // Private mode or a blocked storage API: the page still switches, the choice just does not persist.
    }
    this.document.defaultView?.location.reload();
  }

  set(lang: Lang): void {
    if (lang === this.langSignal()) {
      return;
    }
    this.langSignal.set(lang);
    try {
      localStorage.setItem(STORAGE_KEY, lang);
    } catch {
      // Private mode or a blocked storage API: the choice just does not persist.
    }
    this.applyDocument();
  }

  /** Call after the first render and on every navigation, so a freshly rendered page is translated. */
  refresh(): void {
    if (this.lang() === 'en') {
      this.translateTree(this.document.body);
      this.scheduleTitle();
    }
  }

  /** Dictionary lookup for text built in code rather than in a template. */
  t(arabic: string): string {
    return this.lang() === 'en' ? this.translate(arabic) : arabic;
  }

  private applyDocument(): void {
    const html = this.document.documentElement;
    const lang = this.lang();
    html.setAttribute('lang', lang);
    html.setAttribute('dir', lang === 'ar' ? 'rtl' : 'ltr');
    if (lang === 'en') {
      this.start();
    } else {
      this.stop();
    }
  }

  private start(): void {
    if (!this.document.body) {
      return;
    }
    this.translateTree(this.document.body);
    this.scheduleTitle();
    if (this.observer) {
      return;
    }
    this.observer = new MutationObserver((records) => this.onMutations(records));
    this.observer.observe(this.document.body, {
      childList: true,
      subtree: true,
      characterData: true,
      attributes: true,
      attributeFilter: ATTRS,
    });
    // The router writes the page title after the page renders, so watch the title itself.
    this.headObserver = new MutationObserver(() => this.scheduleTitle());
    this.headObserver.observe(this.document.head, { childList: true, subtree: true, characterData: true });
  }

  private stop(): void {
    this.observer?.disconnect();
    this.observer = null;
    this.headObserver?.disconnect();
    this.headObserver = null;
    if (this.titleOrig !== null) {
      this.document.title = this.titleOrig;
      this.titleOrig = null;
    }
    this.restoreTree(this.document.body);
  }

  private onMutations(records: MutationRecord[]): void {
    if (this.lang() !== 'en') {
      return;
    }
    for (const record of records) {
      if (record.type === 'characterData') {
        if (record.target.nodeType === 3) {
          this.applyText(record.target as Text);
        }
      } else if (record.type === 'attributes' && record.attributeName) {
        this.applyAttr(record.target as Element, record.attributeName);
      } else {
        for (const node of Array.from(record.addedNodes)) {
          if (node.nodeType === 3) {
            this.applyText(node as Text);
          } else if (node.nodeType === 1) {
            this.translateTree(node as Element);
          }
        }
      }
    }
  }

  private translateTree(root: Node | null): void {
    if (!root || root.nodeType !== 1) {
      return;
    }
    const walker = this.document.createTreeWalker(root, NodeFilter.SHOW_ELEMENT | NodeFilter.SHOW_TEXT, {
      acceptNode: (node) => {
        if (node.nodeType === 1) {
          const tag = (node as Element).tagName;
          if (tag === 'SCRIPT' || tag === 'STYLE') {
            return NodeFilter.FILTER_REJECT;
          }
          if ((node as Element).hasAttribute('data-no-translate')) {
            return NodeFilter.FILTER_REJECT;
          }
          return NodeFilter.FILTER_ACCEPT;
        }
        return NodeFilter.FILTER_ACCEPT;
      },
    });
    let node: Node | null = walker.currentNode;
    while (node) {
      if (node.nodeType === 3) {
        this.applyText(node as Text);
      } else {
        const el = node as Element;
        for (const attr of ATTRS) {
          if (el.hasAttribute(attr)) {
            this.applyAttr(el, attr);
          }
        }
      }
      node = walker.nextNode();
    }
  }

  private restoreTree(root: Node | null): void {
    if (!root || root.nodeType !== 1) {
      return;
    }
    const walker = this.document.createTreeWalker(root, NodeFilter.SHOW_ELEMENT | NodeFilter.SHOW_TEXT);
    let node: Node | null = walker.currentNode;
    while (node) {
      if (node.nodeType === 3) {
        const rec = this.textRec.get(node as Text);
        if (rec && (node as Text).nodeValue === rec.applied) {
          (node as Text).nodeValue = rec.orig;
        }
      } else {
        const map = this.attrRec.get(node as Element);
        if (map) {
          for (const [attr, rec] of map) {
            const el = node as Element;
            if (el.getAttribute(attr) === rec.applied) {
              el.setAttribute(attr, rec.orig);
            }
          }
        }
      }
      node = walker.nextNode();
    }
  }

  private applyText(node: Text): void {
    const current = node.nodeValue ?? '';
    if (!current.trim()) {
      return;
    }
    const rec = this.textRec.get(node);
    // A value that is not what we last wrote came from the app, so it is the new original.
    const orig = rec && current === rec.applied ? rec.orig : current;
    const target = this.translate(orig);
    if (target !== current) {
      node.nodeValue = target;
    }
    this.textRec.set(node, { orig, applied: target });
  }

  private applyAttr(el: Element, attr: string): void {
    const current = el.getAttribute(attr) ?? '';
    if (!current.trim()) {
      return;
    }
    let map = this.attrRec.get(el);
    if (!map) {
      map = new Map();
      this.attrRec.set(el, map);
    }
    const rec = map.get(attr);
    const orig = rec && current === rec.applied ? rec.orig : current;
    const target = this.translate(orig);
    if (target !== current) {
      el.setAttribute(attr, target);
    }
    map.set(attr, { orig, applied: target });
  }

  private translate(raw: string): string {
    const lead = /^\s*/.exec(raw)?.[0] ?? '';
    const trail = /\s*$/.exec(raw)?.[0] ?? '';
    const core = raw.trim();
    if (!core) {
      return raw;
    }
    const hit = EN[core];
    if (hit) {
      return lead + hit + trail;
    }
    // A bold label is often rendered as one text node with its colon attached, so look past it.
    if (/[:：]$/.test(core)) {
      const inner = this.translate(core.slice(0, -1)).trim();
      if (inner !== core.slice(0, -1).trim()) {
        return lead + inner + ':' + trail;
      }
    }
    // "label: value" in one node: translate the label, keep the value as written.
    const colon = core.search(/[:：]/);
    if (colon > 0) {
      const label = core.slice(0, colon).trim();
      const rest = core.slice(colon + 1);
      const labelEn = EN[label];
      if (labelEn) {
        return lead + labelEn + ':' + rest + trail;
      }
    }
    // A date range can sit inside a longer node ("09/12/2026 إلى 08/01/2027 · owner@example.com").
    if (core.includes('إلى')) {
      const ranged = core.replace(/(\d{1,2}\/\d{1,2}\/\d{4})\s+إلى\s+(\d{1,2}\/\d{1,2}\/\d{4})/g, '$1 to $2');
      if (ranged !== core) {
        return lead + ranged + trail;
      }
    }
    for (const [pattern, replacement] of PATTERNS) {
      if (pattern.test(core)) {
        return lead + core.replace(pattern, replacement) + trail;
      }
    }
    return raw;
  }

  private scheduleTitle(): void {
    this.translateTitle();
    setTimeout(() => this.translateTitle(), 0);
  }

  /** Route titles are Arabic sentences with a PractiMed suffix, so translate each part. */
  private translateTitle(): void {
    const title = this.document.title;
    if (!title) {
      return;
    }
    const whole = this.translate(title);
    const parts = title.split(' — ');
    const next = whole !== title ? whole.trim() : parts.map((part) => this.translate(part).trim()).join(' — ');
    if (next !== title) {
      if (this.titleOrig === null) {
        this.titleOrig = title;
      }
      this.document.title = next;
    }
  }
}

/** The chosen language for code that formats dates outside Angular's pipes. */
export function uiDateLocale(): string {
  return storedLang() === 'en' ? 'en-GB' : 'ar-EG';
}

/** The chosen language for scripts that draw their own UI, such as the Google button. */
export function uiLang(): 'ar' | 'en' {
  return storedLang();
}

function storedLang(): Lang {
  try {
    return localStorage.getItem(STORAGE_KEY) === 'en' ? 'en' : 'ar';
  } catch {
    return 'ar';
  }
}

function readStoredLang(): Lang {
  try {
    return localStorage.getItem(STORAGE_KEY) === 'en' ? 'en' : 'ar';
  } catch {
    return 'ar';
  }
}
