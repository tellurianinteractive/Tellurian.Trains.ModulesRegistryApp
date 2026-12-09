CREATE VIEW [dbo].[GroupCustomerCargo] AS
SELECT 
	G.Id AS GroupId,
	MON.Names AS OwnerNames,
	M.PrimaryThemeId AS MainThemeId, -- The station's primary module's theme.
	SCC.Id,
	SCC.StationCustomerId,
	S.Id AS StationId,
	S.FullName AS StationName,
	S.[Signature] AS StationSignature,
	SCC.CargoId,
	CD.IsSupply,
	CD.IsInternational,
	CAST (1 AS BIT) AS IsInternal,
	S.IsShadow AS IsShadowYard,
	C.DefaultClasses,
	G.CountryId,
	'#FFFFFF' AS BackColor,
	'#000000' AS ForeColor,
	SC.CustomerName,
	COALESCE(SCC.FromYear, SC.OpenedYear) AS FromYear,
	COALESCE(SCC.UptoYear, SC.ClosedYear) AS UptoYear,
	SCC.Quantity,
	SCC.QuantityUnitId,
	SCC.PackageUnitId,
	SCC.SpecificWagonClass,
	SCC.SpecialCargoName,
	CRT.ShortName AS ReadyTime,
	CRT.IsSpecifiedInLayout AS ReadyTimeIsSpecifiedInLayout,
	COALESCE(SCC.TrackOrArea, SC.TrackOrArea) AS TrackOrArea,
	CASE
		WHEN SCC.TrackOrAreaColor IS NOT NULL AND SCC.TrackOrAreaColor <> '#FFFFFF' THEN SCC.TrackOrAreaColor
		ELSE SC.TrackOrAreaColor
	END AS TrackOrAreaColor,
	SCC.EmptyReturn,
	SCC.MatchReturn,
	SCC.OperatingDayId
FROM 
	[Group] AS G INNER JOIN
	-- The group's modules: owned by the group, or a share owned by a member whose modules are not excluded
	-- (as ModuleService.GetAllInCountryAsync). Whether the group has a locality or a layout doesn't matter.
	[Module] AS M ON EXISTS (
		SELECT 1
		FROM
			[ModuleOwnership] AS MO LEFT JOIN
			[GroupMember] AS GM ON GM.PersonId = MO.PersonId AND GM.GroupId = G.Id AND GM.IsModulesExcluded = 0
		WHERE
			MO.ModuleId = M.Id AND MO.OwnedShare > 0 AND (MO.GroupId = G.Id OR GM.Id IS NOT NULL)) INNER JOIN
	[Station] AS S ON S.PrimaryModuleId = M.Id INNER JOIN
	[ModuleOwnerNames] AS MON ON MON.ModuleId = M.Id INNER JOIN
	[StationCustomer] AS SC ON SC.StationId = S.Id INNER JOIN
	[StationCustomerCargo] AS SCC ON SCC.StationCustomerId = SC.Id INNER JOIN
	[Cargo] AS C ON SCC.CargoId = C.Id INNER JOIN 
	[CargoDirection] AS CD ON SCC.DirectionId = CD.Id INNER JOIN 
	[CargoReadyTime] AS CRT ON CRT.Id = SCC.ReadyTimeId 
WHERE 
	M.FunctionalState > 3


