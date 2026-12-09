---
name: "PractiMed — نظام التصميم"
description: "نظام تصميم طبي-تقني نظيف وموثوق باللغة العربية (RTL) لمنصة PractiMed لاكتشاف فرص التدريب العملي والأجهزة الطبية في المعامل والمستشفيات الخاصة بمصر."
---

## Overview

يمثل نظام التصميم هذا الهوية البصرية لمنصة **PractiMed** (*Connect. Explore. Practice.*)، وهي منصة رقمية مصرية تربط طلاب الكليات والتخصصات الطبية والصحية (علوم المختبرات الطبية، التحاليل الطبية، التكنولوجيا الحيوية، الطب، والتمريض) بالمعامل والمستشفيات الخاصة التي توفر فرص تدريب عملي تحت إشراف متخصص وأجهزة طبية متاحة للتدريب.

تجمع الهوية بين **الوضوح المعاصر** و**الموثوقية الطبية** دون أن تبدو كأنظمة إدارة المستشفيات التقليدية القديمة. يعتمد التصميم على مساحات بيضاء مريحة، تدرج هرمي واضح للمعلومات، ألوان طبية هادئة (الأزرق الكحلي العميق والأزرق المخضر الطبي)، وتخطيط عربي أصيل من اليمين إلى اليسار (`dir="rtl"`) يضع **التدريب العملي** في المقدمة مع إبراز **الأجهزة الطبية** كركيزة أساسية.

## Brand Identity & Logo Usage

- **الاسم الرسمي للمنصة:** `PractiMed` (يُكتب بالإنجليزية `PractiMed` باتجاه `dir="ltr"` مع الحفاظ على واجهة المنصة باللغة العربية RTL).
- **الشعار اللفظي المعتمد (Tagline):** `Connect. Explore. Practice.` — يُستخدم في الصفحة الرئيسية، قسم عن المنصة، وشاشات تسجيل الدخول والتسجيل المناسبة، ولا يُفرض داخل كل شاشة إدارية أو لوحة تحكم.
- **الشعار الأفقي الكامل (`images/practimed_logo.jpg`):** يجمع بين الرمز المعتمد (الدورق المعملي وعقدة الاتصال) والكلمة المميزة `PractiMed` بالأزرق الكحلي (`#002747`) والأخضر المزرق (`#006A61`). يُستخدم في رأس الصفحات العام لسطح المكتب، ترويسة الفواتير القابلة للطباعة، الشريط الجانبي لبوابة مقدمي الخدمة ولوحة الإدارة، وشاشات تسجيل الدخول.
- **الرمز المختصر (`images/practimed_symbol.jpg`):** نسخة الرمز فقط دون نص، وتُستخدم في المساحات الضيقة مثل رأس الهاتف المحمول المدمج أو أيقونة التطبيق مع الحفاظ على النسب الأصلية دون مطّ أو تشويه.
- **الخلفيات الفاتحة والداكنة:** يُعرض الشعار مباشرة على الخلفيات البيضاء النقية (`#FFFFFF` / `light-surface-container-lowest`). عند وضعه على خلفية داكنة أو ملونة (`#002747`)، يُحاط بحاوية بيضاء نظيفة (`bg-light-surface-container-lowest rounded-DEFAULT px-2 py-1`) لضمان أعلى وضوح وتباين.

## Colors

تعتمد لوحة الألوان على **الأزرق الكحلي الطبي** كلون أساسي يعكس الثقة والاحترافية الأكاديمية، مع **الأخضر المزرق (Teal)** كلون ثانوي يرمز إلى الرعاية الصحية والبيئة المعملية الحديثة، على خلفيات فاتحة نظيفة بدرجات الرمادي والأزرق الفاتح جداً لتعزيز القراءة الطويلة للطلاب.

- **Primary (`#002747` / `#0F3D66`):** للأزرار الرئيسية، العناوين المحورية، وروابط التنقل النشطة.
- **Secondary (`#006A61`):** لتمييز فرص التدريب العملي، شارات التخصص، وحالات التوافر الإيجابية.
- **Surfaces (`#F8F9FF` / `#FFFFFF`):** خلفية عامة هادئة مع بطاقات بيضاء نقية لفصل المحتوى بوضوح دون تشتيت.

```yaml
colors:
  light:
    primary: "#002747"
    on-primary: "#FFFFFF"
    primary-container: "#0F3D66"
    on-primary-container: "#D2E4FF"
    secondary: "#006A61"
    on-secondary: "#FFFFFF"
    secondary-container: "#86F2E4"
    on-secondary-container: "#003732"
    tertiary: "#3C1E00"
    on-tertiary: "#FFFFFF"
    tertiary-container: "#FFEEE1"
    on-tertiary-container: "#4B2800"
    error: "#BA1A1A"
    on-error: "#FFFFFF"
    error-container: "#FFDAD6"
    on-error-container: "#93000A"
    background: "#F8F9FF"
    on-background: "#0D1C2E"
    surface: "#F8F9FF"
    surface-dim: "#CCDBF3"
    surface-bright: "#F8F9FF"
    surface-container-lowest: "#FFFFFF"
    surface-container-low: "#EFF4FF"
    surface-container: "#E6EEFF"
    surface-container-high: "#DCE9FF"
    surface-container-highest: "#D5E3FC"
    on-surface: "#0D1C2E"
    surface-variant: "#DFE2EC"
    on-surface-variant: "#42474E"
    outline: "#73777F"
    outline-variant: "#C2C7CF"
    inverse-surface: "#233144"
    inverse-on-surface: "#EAF1FF"
    inverse-primary: "#A3C9FA"
  dark:
    primary: "#A3C9FA"
    on-primary: "#003259"
    primary-container: "#0F3D66"
    on-primary-container: "#D2E4FF"
    secondary: "#6BD8CB"
    on-secondary: "#003732"
    secondary-container: "#005049"
    on-secondary-container: "#B3FFF3"
    tertiary: "#FBB97D"
    on-tertiary: "#4B2800"
    tertiary-container: "#5B3100"
    on-tertiary-container: "#FFDCC0"
    error: "#FFB4AB"
    on-error: "#690005"
    error-container: "#93000A"
    on-error-container: "#FFDAD6"
    background: "#051425"
    on-background: "#D5E3FC"
    surface: "#051425"
    surface-dim: "#051425"
    surface-bright: "#2C3A4D"
    surface-container-lowest: "#010F20"
    surface-container-low: "#0D1C2E"
    surface-container: "#122032"
    surface-container-high: "#1D2B3D"
    surface-container-highest: "#283648"
    on-surface: "#D5E3FC"
    surface-variant: "#42474E"
    on-surface-variant: "#C2C7CF"
    outline: "#8C9199"
    outline-variant: "#42474E"
    inverse-surface: "#D5E3FC"
    inverse-on-surface: "#233144"
    inverse-primary: "#3A618C"
```

## Typography

يستخدم النظام عائلة **IBM Plex Sans Arabic** للعناوين والنصوص العربية لوضوحها العالي وتوازن حروفها على الشاشات الصغيرة والكبيرة، مع **IBM Plex Sans** للنصوص الإنجليزية المصاحبة و**IBM Plex Mono** للمواصفات التقنية والأكواد والأرقام الجدولية (`tabular-nums`).

```yaml
typography:
  display-lg:
    fontFamily: "IBM Plex Sans Arabic"
    fontSize: 40px
    fontWeight: 700
    lineHeight: 54px
    letterSpacing: 0px
  display-lg-mobile:
    fontFamily: "IBM Plex Sans Arabic"
    fontSize: 28px
    fontWeight: 700
    lineHeight: 38px
    letterSpacing: 0px
  headline-lg:
    fontFamily: "IBM Plex Sans Arabic"
    fontSize: 32px
    fontWeight: 700
    lineHeight: 44px
    letterSpacing: 0px
  headline-md:
    fontFamily: "IBM Plex Sans Arabic"
    fontSize: 24px
    fontWeight: 700
    lineHeight: 34px
    letterSpacing: 0px
  headline-sm:
    fontFamily: "IBM Plex Sans Arabic"
    fontSize: 20px
    fontWeight: 600
    lineHeight: 28px
    letterSpacing: 0px
  title-lg:
    fontFamily: "IBM Plex Sans Arabic"
    fontSize: 18px
    fontWeight: 600
    lineHeight: 26px
    letterSpacing: 0px
  title-md:
    fontFamily: "IBM Plex Sans Arabic"
    fontSize: 16px
    fontWeight: 600
    lineHeight: 24px
    letterSpacing: 0px
  title-sm:
    fontFamily: "IBM Plex Sans Arabic"
    fontSize: 14px
    fontWeight: 600
    lineHeight: 20px
    letterSpacing: 0px
  body-lg:
    fontFamily: "IBM Plex Sans Arabic"
    fontSize: 16px
    fontWeight: 400
    lineHeight: 26px
    letterSpacing: 0px
  body-md:
    fontFamily: "IBM Plex Sans Arabic"
    fontSize: 14px
    fontWeight: 400
    lineHeight: 22px
    letterSpacing: 0px
  body-sm:
    fontFamily: "IBM Plex Sans Arabic"
    fontSize: 13px
    fontWeight: 400
    lineHeight: 20px
    letterSpacing: 0px
  label-lg:
    fontFamily: "IBM Plex Sans Arabic"
    fontSize: 14px
    fontWeight: 600
    lineHeight: 20px
    letterSpacing: 0px
  label-md:
    fontFamily: "IBM Plex Sans Arabic"
    fontSize: 12px
    fontWeight: 600
    lineHeight: 16px
    letterSpacing: 0px
  label-sm:
    fontFamily: "IBM Plex Sans Arabic"
    fontSize: 11px
    fontWeight: 500
    lineHeight: 16px
    letterSpacing: 0px
  mono-sm:
    fontFamily: "IBM Plex Mono"
    fontSize: 13px
    fontWeight: 500
    lineHeight: 18px
    letterSpacing: 0px
```

## Layout & Spacing

تتبع جميع الصفحات شبكة متجاوبة من 12 عموداً على سطح المكتب (بحد أقصى `1280px` مع هوامش جانبية `24px`)، وتتحول إلى 8 أعمدة على الأجهزة اللوحية و4 أعمدة مرنة على الهواتف الذكية بهوامش `16px`. جميع المسافات مبنية على مضاعفات `4px` و`8px` لضمان اتساق الإيقاع البصري. التخطيط الأساسي من اليمين إلى اليسار (`dir="rtl"`) مع دعم التبديل إلى الإنجليزية (`dir="ltr"`).

```yaml
spacing:
  gutter-xs: 4px
  gutter-sm: 8px
  gutter-md: 16px
  gutter-lg: 24px
  gutter-xl: 32px
  section: 56px
  page-margin: 24px
```

## Elevation & Depth

يعتمد النظام على **الطبقات اللونية والحدود الدقيقة** بدلاً من الظلال الثقيلة أو التدرجات اللونية المبالغ فيها:
- الخلفية الأساسية: `light-surface` (`#F8F9FF`).
- البطاقات والحاويات التفاعلية: `light-surface-container-lowest` (`#FFFFFF`) مع إطار خفيف `1px` بلون `light-outline-variant`.
- المساحات الثانوية والشارات: `light-surface-container-low` (`#EFF4FF`).
- يُمنع استخدام تأثيرات الضبابية (`backdrop-blur`) أو التدرجات الزخرفية المبالغ فيها للحفاظ على وضوح النصوص الطبية وسرعة الأداء على هواتف الطلاب.

## Shapes

زوايا دائرية متوازنة تعكس الطابع الطبي الحديث والودود:

```yaml
rounded:
  sm: 6px
  DEFAULT: 8px
  md: 12px
  lg: 16px
  xl: 20px
  full: 9999px
```

## Motion & Micro-interaction

حركة هادئة وسريعة تخدم التغذية الراجعة الفورية فقط دون أي حركات زخرفية متكررة أو تشتيت بصري.

```yaml
motion:
  state-change:
    duration: 120ms
    delay: 0ms
    timingFunction: ease-out
  surface-enter:
    duration: 220ms
    delay: 0ms
    timingFunction: cubic-bezier(0.2, 0, 0, 1)
  surface-exit:
    duration: 150ms
    delay: 0ms
    timingFunction: cubic-bezier(0.3, 0, 1, 1)
```

## Voice & Content Strategy

- **نبرة الخطاب:** عربية واضحة، مباشرة، ومألوفة لطلاب الجامعات المصرية ومقدمي الخدمات الطبية؛ خالية من التعقيد الإداري أو المصطلحات التسويقية المبالغ فيها.
- **الوضوح والأمان:** توضيح أن جميع البيانات والصور مقدمة من المعامل والمستشفيات، وأن التدريب العملي واستخدام الأجهزة يتم تحت إشراف متخصص، دون ادعاء اعتماد رسمي أو توثيق غير موجود.
- **تسمية الأزرار:** أفعال واضحة ومحددة مثل «عرض التفاصيل»، «تواصل مع المعمل»، «استكشف التدريب»، «سجّل منشأتك».
- **الأسعار والأرقام:** استخدام الجنيه المصري (`ج.م`) للمحتوى التجريبي مع عبارة «تواصل مع مقدم التدريب للتفاصيل» عند عدم توفر سعر محدد.

## Components

Component implementations live as individual HTML sticker sheet files in
`components/`. Each file contains the canonical, styled HTML components with
`<!-- COMPONENT: name -->` comment markers. Read each file before use.

- **Badge** → `@components/badge.html` — `badge-numeric`, `badge-dot`
- **Button** → `@components/button.html` — `button-primary`, `button-icon`, `button-with-icon`
- **Card** → `@components/card.html` — `card-elevated`, `card-action`, `card-interactive`, `card-interactive-2`
- **Searchbar** → `@components/searchbar.html` — `searchbar-standard`, `searchbar-with-suggestions`
