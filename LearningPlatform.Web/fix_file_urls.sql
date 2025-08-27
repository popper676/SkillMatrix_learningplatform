-- Fix file URLs to use new secure file format
USE learningplatformdb;

-- Disable safe update mode temporarily
SET SQL_SAFE_UPDATES = 0;

-- Update Course thumbnails
UPDATE Courses 
SET ThumbnailUrl = CONCAT('/secure-file/images/', SUBSTRING_INDEX(ThumbnailUrl, '/', -1))
WHERE ThumbnailUrl LIKE '%uploads/images%' OR ThumbnailUrl LIKE '%/images/%';

-- Update Module images
UPDATE Modules 
SET ImageUrl = CONCAT('/secure-file/images/', SUBSTRING_INDEX(ImageUrl, '/', -1))
WHERE ImageUrl LIKE '%uploads/images%' OR ImageUrl LIKE '%/images/%';

-- Update Module videos
UPDATE Modules 
SET VideoUrl = CONCAT('/secure-file/videos/', SUBSTRING_INDEX(VideoUrl, '/', -1))
WHERE VideoUrl LIKE '%uploads/videos%' OR VideoUrl LIKE '%/videos/%';

-- Update Module documents
UPDATE Modules 
SET DocumentUrl = CONCAT('/secure-file/documents/', SUBSTRING_INDEX(DocumentUrl, '/', -1))
WHERE DocumentUrl LIKE '%uploads/documents%' OR DocumentUrl LIKE '%/documents/%';

-- Update UserProfile profile pictures
UPDATE UserProfiles 
SET ProfilePictureUrl = CONCAT('/secure-file/images/', SUBSTRING_INDEX(ProfilePictureUrl, '/', -1))
WHERE ProfilePictureUrl LIKE '%uploads/images%' OR ProfilePictureUrl LIKE '%/images/%';

-- Re-enable safe update mode
SET SQL_SAFE_UPDATES = 1;

-- Show updated records
SELECT 'Courses' as TableName, Id, Title, ThumbnailUrl FROM Courses WHERE ThumbnailUrl IS NOT NULL
UNION ALL
SELECT 'Modules' as TableName, Id, Title, ImageUrl FROM Modules WHERE ImageUrl IS NOT NULL
UNION ALL
SELECT 'Modules' as TableName, Id, Title, VideoUrl FROM Modules WHERE VideoUrl IS NOT NULL
UNION ALL
SELECT 'Modules' as TableName, Id, Title, DocumentUrl FROM Modules WHERE DocumentUrl IS NOT NULL
UNION ALL
SELECT 'UserProfiles' as TableName, Id, FullName, ProfilePictureUrl FROM UserProfiles WHERE ProfilePictureUrl IS NOT NULL;
