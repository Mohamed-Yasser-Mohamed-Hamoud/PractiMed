# Demo and test data cleanup

Status: plan only. Nothing has been deleted or hidden on the live site.
Script: `docs/sql/demo-data-cleanup.sql` (flattened, one statement per line, for Adminer).

## What is on the live site now (read from the live API, 9 Dec 2026)

| What | Count | Detail |
| --- | --- | --- |
| Facilities in the catalogue | 6 | 5 flagged `IsDemoData = 1` (ids 1-5, names end in "نموذج تجريبي"), 1 real row created through the app (id 8, "معمل النيل للتحاليل (تجريبي)", Gold) |
| Published articles | 1 | id 1, "دليل الطالب لاختيار معمل التحاليل المناسب", on facility 8 |
| Reviews on facility 8 | 0 | the public reviews endpoint returns an empty list |
| Test logins | 2 | `test.student.01@example.com`, `provider.test.01@example.com` (owns facility 8) |

Two separate piles of data, and they need different treatment:

1. **The demo catalogue** (the five "نموذج تجريبي" facilities with their equipment, training and images).
   It shipped with the migrations so the catalogue would not be empty. It is not his data, and it is
   what makes the site look like a sample instead of a product.
2. **The test accounts** (facility 8, its article, the student, the comment). These exist because we
   tested sign-up, the Gold plan, review moderation and article publishing on the live site.

## Stage 1: reversible hide (safe to run today)

```sql
UPDATE Facilities SET IsActive = 0 WHERE IsDemoData = 1;
```

- **What it removes:** the five demo facilities disappear from the catalogue, search, the home page
  and their profile pages, because every catalogue query already requires `IsActive = 1`. Their
  equipment and training go with them, since those queries require an active facility.
- **What it does not touch:** the test facility (id 8), its article, both test logins, all reference
  data (governorates, specialties, equipment categories, facility types), and the admin accounts.
- **Reversible:** yes, completely. `UPDATE Facilities SET IsActive = 1 WHERE IsDemoData = 1;` puts
  them back exactly as they were. No row is deleted, no schema change.
- **Not hidden by this:** the article on facility 8 stays visible, because articles are listed from
  their own table. Hiding it needs the article set back to Draft, or stage 2.

## Stage 2: permanent removal (only after he is happy)

Runs the `DELETE` statements in `docs/sql/demo-data-cleanup.sql`, children before parents:
reviews, articles, daily metrics, lifetime metrics, plan-change log, training images, training,
equipment images, equipment, facility images, specialties, contacts, then the facilities. Then the
two test logins and the student's profile and reviews.

- **What it removes:** the five demo facilities and everything hanging off them, facility 8 with its
  article and metrics, and the two test logins with the student's reviews and comments.
- **Reversible only through the backup.** Before stage 2, export the database from the hosting panel
  (Databases -> Export -> SQL) and keep the file. Restoring that file puts every deleted row back.
  Without that file, stage 2 is permanent.
- **Left in place:** reference data, the admin accounts and their permissions, audit log entries
  (they are a history of admin actions, not demo content).

## Notes

- Google sign-in stores no separate link row: it creates or matches a normal `Users` row by email.
  Deleting the test user removes the whole Google connection for it.
- The test facility is named "… (تجريبي)" and its email is `provider.test.01@example.com`, so it is
  obvious in the catalogue that it is a test. It stays until he says otherwise.
- If he wants the catalogue to look real before he has his own listings, the honest options are his
  own first facilities, or the demo rows kept but clearly marked as samples on the card (the home
  page teaser already does that). Filling the catalogue with convincing fake facilities is the one
  option I would not take.
