-- seed-rollen.sql
-- Ken de Editor-rol toe aan editor@portfolio.nl
-- Ken de Admin-rol toe aan admin@portfolio.nl
-- Uitvoeren na het aanmaken van de gebruikers via seed.ps1

-- Editor
INSERT INTO AspNetUserRoles (UserId, RoleId)
SELECT u.Id, r.Id
FROM AspNetUsers u, AspNetRoles r
WHERE u.Email = 'editor@portfolio.nl' AND r.Name = 'Editor'
AND NOT EXISTS (
    SELECT 1 FROM AspNetUserRoles
    WHERE UserId = u.Id AND RoleId = r.Id
);

-- Admin
INSERT INTO AspNetUserRoles (UserId, RoleId)
SELECT u.Id, r.Id
FROM AspNetUsers u, AspNetRoles r
WHERE u.Email = 'admin@portfolio.nl' AND r.Name = 'Admin'
AND NOT EXISTS (
    SELECT 1 FROM AspNetUserRoles
    WHERE UserId = u.Id AND RoleId = r.Id
);

-- Controleer het resultaat
SELECT u.Email, r.Name AS Rol
FROM AspNetUsers u
JOIN AspNetUserRoles ur ON u.Id = ur.UserId
JOIN AspNetRoles r ON ur.RoleId = r.Id;
