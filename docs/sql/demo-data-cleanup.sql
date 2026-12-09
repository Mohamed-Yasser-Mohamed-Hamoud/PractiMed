-- PractiMed: demo and test data cleanup.
-- Run these as separate statements (Adminer in the hosting panel splits on ';' and rejects GO /
-- BEGIN TRANSACTION). Nothing here changes the schema.
--
-- STEP 0 - BACKUP, before anything else. This is what makes the rest reversible.
--   Hosting panel -> Databases -> your SQL Server database -> Export -> format SQL -> download.
--   Keep that file. Restoring it puts every row below back exactly as it was.
--
-- STEP 1 - LOOK FIRST. These four reads change nothing.

SELECT Id, NameAr, IsDemoData, IsActive, ApprovalStatus, Plan FROM Facilities ORDER BY Id;

SELECT COUNT(*) AS DemoFacilities FROM Facilities WHERE IsDemoData = 1;

SELECT Id, NameAr, OwnerUserId, Plan, PlanExpiresAt, PlanNote FROM Facilities WHERE IsDemoData = 0;

SELECT Id, Email, RoleId FROM Users WHERE Email IN ('test.student.01@example.com', 'provider.test.01@example.com');

-- STEP 2 - REVERSIBLE HIDE. Nothing is deleted; the rows stop appearing in the catalogue, search
-- and facility pages because every catalogue query requires IsActive = 1. Revert with step 2R.

UPDATE Facilities SET IsActive = 0 WHERE IsDemoData = 1;

-- 2R - undo the hide (back to exactly how it was):
-- UPDATE Facilities SET IsActive = 1 WHERE IsDemoData = 1;

-- STEP 3 - PERMANENT REMOVAL, only after he is happy and only with the STEP 0 backup in hand.
-- Order matters: children before parents. Replace @TestFacilityId / @TestProviderId /
-- @TestStudentId with the ids STEP 1 returned (the test facility was id 8 when this was written).

-- 3a. The demo catalogue (the five "نموذج تجريبي" facilities) and everything hanging off it.
DELETE FROM Reviews WHERE TargetType = 'Facility' AND FacilityId IN (SELECT Id FROM Facilities WHERE IsDemoData = 1);
DELETE FROM Articles WHERE FacilityId IN (SELECT Id FROM Facilities WHERE IsDemoData = 1);
DELETE FROM FacilityDailyMetrics WHERE FacilityId IN (SELECT Id FROM Facilities WHERE IsDemoData = 1);
DELETE FROM FacilityMetricTotals WHERE FacilityId IN (SELECT Id FROM Facilities WHERE IsDemoData = 1);
DELETE FROM PlanChangeLogs WHERE FacilityId IN (SELECT Id FROM Facilities WHERE IsDemoData = 1);
DELETE FROM TrainingImages WHERE TrainingOpportunityId IN (SELECT t.Id FROM TrainingOpportunities t JOIN Facilities f ON f.Id = t.FacilityId WHERE f.IsDemoData = 1);
DELETE FROM TrainingOpportunities WHERE FacilityId IN (SELECT Id FROM Facilities WHERE IsDemoData = 1);
DELETE FROM EquipmentImages WHERE EquipmentId IN (SELECT e.Id FROM Equipment e JOIN Facilities f ON f.Id = e.FacilityId WHERE f.IsDemoData = 1);
DELETE FROM Equipment WHERE FacilityId IN (SELECT Id FROM Facilities WHERE IsDemoData = 1);
DELETE FROM FacilityImages WHERE FacilityId IN (SELECT Id FROM Facilities WHERE IsDemoData = 1);
DELETE FROM FacilitySpecialties WHERE FacilityId IN (SELECT Id FROM Facilities WHERE IsDemoData = 1);
DELETE FROM FacilityContacts WHERE FacilityId IN (SELECT Id FROM Facilities WHERE IsDemoData = 1);
DELETE FROM Facilities WHERE IsDemoData = 1;

-- 3b. The test facility created through the app, its article, and its provider login.
--     Substitute the real ids from STEP 1 before running.
DELETE FROM Reviews WHERE TargetType = 'Facility' AND FacilityId = 8;
DELETE FROM Articles WHERE FacilityId = 8;
DELETE FROM FacilityDailyMetrics WHERE FacilityId = 8;
DELETE FROM FacilityMetricTotals WHERE FacilityId = 8;
DELETE FROM PlanChangeLogs WHERE FacilityId = 8;
DELETE FROM TrainingImages WHERE TrainingOpportunityId IN (SELECT Id FROM TrainingOpportunities WHERE FacilityId = 8);
DELETE FROM TrainingOpportunities WHERE FacilityId = 8;
DELETE FROM EquipmentImages WHERE EquipmentId IN (SELECT Id FROM Equipment WHERE FacilityId = 8);
DELETE FROM Equipment WHERE FacilityId = 8;
DELETE FROM FacilityImages WHERE FacilityId = 8;
DELETE FROM FacilitySpecialties WHERE FacilityId = 8;
DELETE FROM FacilityContacts WHERE FacilityId = 8;
DELETE FROM Facilities WHERE Id = 8;

-- 3c. The test student: their reviews and comments, their profile row, then the login.
--     (Reviews.StudentUserId holds both "reviews about a student" and comments a student wrote;
--     clear both directions.)
DELETE FROM Reviews WHERE StudentUserId = (SELECT Id FROM Users WHERE Email = 'test.student.01@example.com');
DELETE FROM Reviews WHERE AuthorUserId = (SELECT Id FROM Users WHERE Email = 'test.student.01@example.com');
DELETE FROM StudentProfiles WHERE UserId = (SELECT Id FROM Users WHERE Email = 'test.student.01@example.com');
DELETE FROM Users WHERE Email = 'test.student.01@example.com';

-- 3d. The provider login that owned the test facility (run only after 3b cleared its facilities).
DELETE FROM Users WHERE Email = 'provider.test.01@example.com';

-- STEP 4 - CHECK. Every count below should be 0, and the catalogue should show only his own rows.
SELECT COUNT(*) AS DemoFacilitiesLeft FROM Facilities WHERE IsDemoData = 1;
SELECT COUNT(*) AS TestUsersLeft FROM Users WHERE Email IN ('test.student.01@example.com', 'provider.test.01@example.com');
SELECT COUNT(*) AS FacilitiesLeft FROM Facilities;
