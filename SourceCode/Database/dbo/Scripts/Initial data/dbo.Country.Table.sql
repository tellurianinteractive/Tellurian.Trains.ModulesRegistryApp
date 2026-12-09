SET IDENTITY_INSERT [dbo].[Country] ON 
GO
INSERT [dbo].[Country] ([Id], [EnglishName], [DomainSuffix], [Languages], [TimeZoneName], [IsFullySupported]) VALUES (1, N'Sweden', N'se', N'sv', NULL, 1)
GO
INSERT [dbo].[Country] ([Id], [EnglishName], [DomainSuffix], [Languages], [TimeZoneName], [IsFullySupported]) VALUES (2, N'Norway', N'no', N'nb', NULL, 1)
GO
INSERT [dbo].[Country] ([Id], [EnglishName], [DomainSuffix], [Languages], [TimeZoneName], [IsFullySupported]) VALUES (3, N'Denmark', N'dk', N'da', NULL, 1)
GO
INSERT [dbo].[Country] ([Id], [EnglishName], [DomainSuffix], [Languages], [TimeZoneName], [IsFullySupported]) VALUES (4, N'Germany', N'de', N'de', NULL, 1)
GO
INSERT [dbo].[Country] ([Id], [EnglishName], [DomainSuffix], [Languages], [TimeZoneName], [IsFullySupported]) VALUES (5, N'Switzerland', N'ch', N'de', NULL, 1)
GO
INSERT [dbo].[Country] ([Id], [EnglishName], [DomainSuffix], [Languages], [TimeZoneName], [IsFullySupported]) VALUES (6, N'United Kingdom', N'uk', N'en', NULL, 1)
GO
INSERT [dbo].[Country] ([Id], [EnglishName], [DomainSuffix], [Languages], [TimeZoneName], [IsFullySupported]) VALUES (7, N'Netherlands', N'nl', N'nl', NULL, 0)
GO
INSERT [dbo].[Country] ([Id], [EnglishName], [DomainSuffix], [Languages], [TimeZoneName], [IsFullySupported]) VALUES (8, N'Italy', N'it', N'it', NULL, 0)
GO
INSERT [dbo].[Country] ([Id], [EnglishName], [DomainSuffix], [Languages], [TimeZoneName], [IsFullySupported]) VALUES (9, N'Poland', N'pl', N'pl', NULL, 0)
GO
INSERT [dbo].[Country] ([Id], [EnglishName], [DomainSuffix], [Languages], [TimeZoneName], [IsFullySupported]) VALUES (10, N'France', N'fr', N'fr', NULL, 0)
GO
INSERT [dbo].[Country] ([Id], [EnglishName], [IsoCode], [DomainSuffix], [Languages], [PhoneNumber], [TimeZoneName], [IsFullySupported], [Currency]) VALUES (15, N'Finland', N'FI', N'fi', N'fi,sv', 358, N'Europe/Helsinki', 0, N'EUR')
GO
SET IDENTITY_INSERT [dbo].[Country] OFF
GO
