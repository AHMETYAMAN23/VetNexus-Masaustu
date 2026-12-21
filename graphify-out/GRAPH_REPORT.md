# Graph Report - desktop + docs  (2026-12-21)

## Corpus Check
- Corpus is ~36,351 words - fits in a single context window. You may not need a graph.

## Summary
- 2003 nodes · 3362 edges · 130 communities (119 shown, 11 thin omitted)
- Extraction: 96% EXTRACTED · 4% INFERRED · 0% AMBIGUOUS · INFERRED: 140 edges (avg confidence: 0.85)
- Token cost: 0 input · 0 output

## Community Hubs (Navigation)
- DataAccess/Configurations: EntityConfiguration
- DataAccess/Repositories: IUnitOfWork
- UI/Common: Inputs.cs
- DataAccess/Configurations: EntityTypeBuilder
- Entities/Messaging: OutgoingMessage
- UI/Common: ModulePage
- docs: docs/ANALIZ.md
- DataAccess/Configurations: VetNexus.DataAccess.Configurations
- Entities/Enums: ClinicEnums.cs
- UI: VetNexus.UI
- DataAccess/Configurations: 11. Şema sapmaları
- Entities/Reproduction: ReproductionRecord
- DataAccess/Configurations: AnimalConfigurations.cs
- DataAccess/Configurations: ReproductionConfigurations.cs
- Business/Identity: OOP kavramları nerede
- Entities/Clinic: TestResult
- Entities/People: Customer
- Entities/Preventive: PreventiveProcedure
- DataAccess/Configurations: PeopleConfigurations.cs
- DataAccess/Seed: Guid
- UI: MainForm
- Entities/Clinic: Treatment
- Entities/Laboratory: DeviceProfile
- .: VetNexus.UI.Common
- Entities/Enums: ReproductionEnums.cs
- Entities/Animals: Animal
- Entities/Clinic: ConsentForm
- UI/Common: EditDialog
- Tests/Infrastructure: ServiceTest
- Entities/Clinic: Examination
- Entities/Clinic: LabValue
- Entities/Enums: AnimalEnums.cs
- Entities/Reproduction: SyncProtocolRun
- Entities/Stock: StockItem
- Business/Common: Permission
- Entities/Clinic: Surgery
- Entities/Enums: LaboratoryEnums.cs
- Entities/Field: FieldSettings
- Entities/Finance: AccountEntry
- Entities/Reproduction: SyncProtocolTask
- Entities/Stock: StockBatch
- Entities/Animals: DateOnly
- Entities/People: VeterinarianWorkingHour
- Business/Common: ServiceBase
- DataAccess/Seed: List
- DataAccess/Configurations: FinanceConfigurations.cs
- Business/Common: Result
- DataAccess/Configurations: StockConfigurations.cs
- Entities/Animals: ExoticAnimal
- Entities/Animals: Pet
- Entities/Animals: PoultryFlock
- Entities/Animals: RegisteredAnimal
- Entities/Enums: SurgeryType
- Entities/Field: FieldTask
- Entities/Preventive: PreventiveApplication
- UI/Common: LoginForm
- Business: .AddVetNexus()
- DataAccess: VetNexusDbContext
- Entities/Laboratory: IncomingResult
- DataAccess/Repositories: VetNexus.Entities
- Business/Common: Validator
- Entities/Clinic: Appointment
- Entities/People: Farm
- docs: docs/MIMARI.md
- Entities/Animals: ExoticAssessment
- Entities/Clinic: DischargeInstruction
- Entities/Common: BaseEntity
- Entities/Enums: SampleType
- Entities/Finance: Expense
- Entities/People: Veterinarian
- Entities/Preventive: BulkApplication
- Entities/Stock: StockMovement
- Entities/Animals: MilkMeasurement
- Entities/Animals: CareCondition
- Entities/Finance: ChequeNote
- UI/Common: DataGrid
- DataAccess: .AddDataAccess()
- Entities/Animals: Breed
- Entities/Animals: MoltRecord
- Entities/Enums: ProcedureType
- Entities/Reproduction: SyncProtocolStep
- docs: docs/ILERLEME.md
- Entities/Enums: AnimalGroup
- Entities/Enums: AnimalKind
- Entities/Enums: system_componentmodel
- Entities/Enums: ServiceType
- Entities/Enums: LabPanel
- Entities/Laboratory: LabParameter
- Entities/Laboratory: LabReferenceRange
- Entities/Laboratory: Sample
- .: LabCatalogData
- Business/Common: Formatting
- Entities/Clinic: Hospitalization
- Entities/Clinic: HospitalizationNote
- Entities/Enums: FieldEnums.cs
- Entities/Enums: FinanceEnums.cs
- Entities/Enums: Role
- Entities/Field: FieldPlan
- Entities/People: User
- Business/Common: VetNexus.Business.Common
- DataAccess/Seed: VetNexus.DataAccess.Seed
- Entities/Enums: AnimalTypes.cs
- Entities/Animals: ExoticSpecies
- Entities/Clinic: ExaminationPrescription
- Entities/Enums: StockMovementType
- Entities/Finance: PaymentAllocation
- Entities/Preventive: Product
- Entities/Reproduction: InseminationSettings
- Entities/Reproduction: ReproductionParameter
- Tests/Infrastructure: TestDatabase
- Business/Common: DateTime
- Entities/Animals: WeightMeasurement
- Entities/Enums: AdministrationRoute
- Entities/Enums: LabFlag
- Entities/Enums: FarmType
- Entities/Enums: RuleType
- Entities/Enums: ReproductionEventType
- Entities/Finance: ServicePrice
- Entities/Reproduction: Bull
- Entities/Stock: StockWithdrawalPeriod
- UI/Common: .Execute()
- UI/Common: Navigation.cs
- Entities/Enums: ExitReason
- Entities/Enums: ExoticTracking
- Entities/Enums: FieldTaskType
- Entities/Enums: PaymentMethod
- Entities/Enums: StockUnit
- Entities/Laboratory: LabFile
- .: EnumText
- Entities/Common: SequentialGuid.cs

## God Nodes (most connected - your core abstractions)
1. `BaseEntity` - 77 edges
2. `EntityConfiguration` - 74 edges
3. `PreventiveProcedure` - 49 edges
4. `ReproductionRecord` - 47 edges
5. `DemoDataBuilder` - 43 edges
6. `Animal` - 43 edges
7. `TestResult` - 42 edges
8. `Veterinarian` - 40 edges
9. `RegisteredAnimal` - 38 edges
10. `VetNexus.Entities` - 35 edges

## Surprising Connections (you probably didn't know these)
- `11. Şema sapmaları` --references--> `Kind`  [EXTRACTED]
  docs/MIMARI.md → desktop/VetNexus.Entities/Animals/AnimalRecords.cs
- `8. Hata yönetimi` --references--> `GlobalExceptionHandler`  [EXTRACTED]
  docs/MIMARI.md → desktop/VetNexus.UI/Common/GlobalExceptionHandler.cs
- `OOP kavramları nerede` --references--> `ServiceBase`  [EXTRACTED]
  docs/FOY_UYUM.md → desktop/VetNexus.Business/Common/ServiceBase.cs
- `OOP kavramları nerede` --references--> `EntityConfiguration`  [EXTRACTED]
  docs/FOY_UYUM.md → desktop/VetNexus.DataAccess/Configurations/EntityConfiguration.cs
- `OOP kavramları nerede` --references--> `UnitOfWork`  [EXTRACTED]
  docs/FOY_UYUM.md → desktop/VetNexus.DataAccess/Repositories/UnitOfWork.cs

## Import Cycles
- None detected.

## Communities (130 total, 11 thin omitted)

### Community 0 - "DataAccess/Configurations: EntityConfiguration"
Cohesion: 0.07
Nodes (15): AntibioticSusceptibilityConfiguration, AppointmentConfiguration, ConsentTemplateConfiguration, CriticalAntibioticConfiguration, DischargeInstructionConfiguration, ExaminationConfiguration, ExaminationPrescriptionConfiguration, FeastOfSacrificeDateConfiguration (+7 more)

### Community 1 - "DataAccess/Repositories: IUnitOfWork"
Cohesion: 0.08
Nodes (9): IRepository, IUnitOfWork, UnitOfWorkExtensions, Repository, ConcurrencyException, UnitOfWork, UnitOfWorkFactory, 2. Solution yapısı (+1 more)

### Community 2 - "UI/Common: Inputs.cs"
Cohesion: 0.06
Nodes (20): CheckList, CheckedValues, Choice, Value, Choices, DateInput, Date, Required (+12 more)

### Community 3 - "DataAccess/Configurations: EntityTypeBuilder"
Cohesion: 0.09
Nodes (11): ConsentFormConfiguration, DeviceColumnMappingConfiguration, DeviceProfileConfiguration, IncomingResultConfiguration, LabFileConfiguration, LabPanelConfiguration, LabParameterConfiguration, LabReferenceRangeConfiguration (+3 more)

### Community 4 - "Entities/Messaging: OutgoingMessage"
Cohesion: 0.06
Nodes (32): MessageChannel, Sms, WhatsApp, MessageStatus, Failed, NoConsent, Queued, Sent (+24 more)

### Community 5 - "UI/Common: ModulePage"
Cohesion: 0.10
Nodes (7): ModulePage, Body, Toolbar, ButtonKind, Danger, Primary, Secondary

### Community 6 - "docs: docs/ANALIZ.md"
Cohesion: 0.06
Nodes (32): 1. Uygulamanın amacı, 2. Kullanıcı rolleri ve yetkileri, 3.10 Mesajlaşma, 3.11 Laboratuvar, 3.12 Ortak / sistem, 3.13 Enum listesi, 3.1 Kişiler, 3.2 İşletme (+24 more)

### Community 7 - "DataAccess/Configurations: VetNexus.DataAccess.Configurations"
Cohesion: 0.08
Nodes (10): VetNexus.DataAccess.Configurations, FieldPlanConfiguration, FieldSettingsConfiguration, FieldTaskConfiguration, MessageTemplateConfiguration, OutgoingMessageConfiguration, BulkApplicationConfiguration, PreventiveApplicationConfiguration (+2 more)

### Community 8 - "Entities/Enums: ClinicEnums.cs"
Cohesion: 0.06
Nodes (31): AppointmentStatus, Arrived, Cancelled, Completed, NoShow, Planned, DischargeInstructionStatus, Approved (+23 more)

### Community 9 - "UI: VetNexus.UI"
Cohesion: 0.08
Nodes (30): VetNexus.Business, net8.0, Microsoft.NET.Sdk, VetNexus.DataAccess, net8.0, Microsoft.EntityFrameworkCore.Design (8.0.22), Microsoft.NET.Sdk, VetNexus.Entities (+22 more)

### Community 10 - "DataAccess/Configurations: 11. Şema sapmaları"
Cohesion: 0.11
Nodes (13): AnimalConfiguration, CattleConfiguration, ExoticAnimalConfiguration, HorseConfiguration, PetConfiguration, PoultryFlockConfiguration, RegisteredAnimalConfiguration, Identity (+5 more)

### Community 11 - "Entities/Reproduction: ReproductionRecord"
Cohesion: 0.07
Nodes (29): ReproductionRecord, Animal, AnimalId, BirthEase, Bull, BullId, Date, EstrusAt (+21 more)

### Community 12 - "DataAccess/Configurations: AnimalConfigurations.cs"
Cohesion: 0.10
Nodes (9): BreedConfiguration, CareConditionConfiguration, ExoticAssessmentConfiguration, ExoticSettingsConfiguration, ExoticSpeciesConfiguration, MilkMeasurementConfiguration, MoltRecordConfiguration, PoultryDeathConfiguration (+1 more)

### Community 13 - "DataAccess/Configurations: ReproductionConfigurations.cs"
Cohesion: 0.10
Nodes (9): BullConfiguration, InseminationSettingsConfiguration, InseminatorConfiguration, ReproductionParameterConfiguration, ReproductionRecordConfiguration, SyncProtocolConfiguration, SyncProtocolRunConfiguration, SyncProtocolStepConfiguration (+1 more)

### Community 14 - "Business/Identity: OOP kavramları nerede"
Cohesion: 0.12
Nodes (10): Permissions, CurrentUser, AuthService, IAuthService, ChangePasswordDialog, 9. Web'e özgü kısımlar ve masaüstü karşılıkları, OOP kavramları nerede, Adım 5 (+2 more)

### Community 15 - "Entities/Clinic: TestResult"
Cohesion: 0.08
Nodes (26): TestResult, Animal, AnimalId, AttachmentPath, CollectedAt, Date, DeviceName, Examination (+18 more)

### Community 16 - "Entities/People: Customer"
Cohesion: 0.08
Nodes (25): CompanyCustomer, ContactPerson, DisplayName, IdentityNo, TaxNo, TaxOffice, Title, Customer (+17 more)

### Community 17 - "Entities/Preventive: PreventiveProcedure"
Cohesion: 0.08
Nodes (26): PreventiveProcedure, DairyCondition, DayOffset, DaysBetweenDoses, DefaultProduct, DefaultProductId, DoseNo, EndMonth (+18 more)

### Community 18 - "DataAccess/Configurations: PeopleConfigurations.cs"
Cohesion: 0.11
Nodes (8): CompanyCustomerConfiguration, CustomerConfiguration, FarmConfiguration, PersonCustomerConfiguration, UserConfiguration, VeterinarianConfiguration, VeterinarianLeaveConfiguration, VeterinarianWorkingHourConfiguration

### Community 20 - "UI: MainForm"
Cohesion: 0.14
Nodes (6): VetNexus.UI, GlobalExceptionHandler, MainForm, IsLogout, MissingSettingException, Program

### Community 21 - "Entities/Clinic: Treatment"
Cohesion: 0.09
Nodes (23): Treatment, Animal, AnimalId, Days, Diagnosis, Dose, DoseUnit, EggWithdrawalEnd (+15 more)

### Community 22 - "Entities/Laboratory: DeviceProfile"
Cohesion: 0.09
Nodes (22): DeviceColumnMapping, Column, ParameterCode, Profile, ProfileId, DeviceProfile, DateColumn, DeviceName (+14 more)

### Community 23 - ".: VetNexus.UI.Common"
Cohesion: 0.12
Nodes (3): VetNexus.UI.Forms, VetNexus.Business.Identity, VetNexus.UI.Common

### Community 24 - "Entities/Enums: ReproductionEnums.cs"
Cohesion: 0.09
Nodes (21): BirthEase, Assisted, Difficult, Easy, EstrusDetectionMethod, Observation, Pedometer, TailPaint (+13 more)

### Community 25 - "Entities/Animals: Animal"
Cohesion: 0.10
Nodes (20): Animal, BirthDate, Color, DeathCause, EarTag, ExpectedBirthDate, HasActiveCycle, IsPregnant (+12 more)

### Community 26 - "Entities/Clinic: ConsentForm"
Cohesion: 0.10
Nodes (21): ConsentForm, AnaesthesiaApproved, Animal, AnimalId, Customer, CustomerId, EstimatedFeeMax, EstimatedFeeMin (+13 more)

### Community 27 - "UI/Common: EditDialog"
Cohesion: 0.13
Nodes (3): EditDialog, FullWidth, SuccessMessage

### Community 28 - "Tests/Infrastructure: ServiceTest"
Cohesion: 0.17
Nodes (6): IUnitOfWorkFactory, AuthServiceTests, Auth, ServiceTest, Today, SeedTests

### Community 29 - "Entities/Clinic: Examination"
Cohesion: 0.10
Nodes (19): CriticalAntibiotic, Name, Examination, Animal, AnimalId, Appointment, AppointmentId, Complaint (+11 more)

### Community 30 - "Entities/Clinic: LabValue"
Cohesion: 0.10
Nodes (19): AntibioticSusceptibility, Antibiotic, Result, TestResult, TestResultId, LabValue, Code, CriticalHigh (+11 more)

### Community 31 - "Entities/Enums: AnimalEnums.cs"
Cohesion: 0.11
Nodes (18): CattleUse, Beef, Combined, Dairy, MilkingSession, Evening, Morning, MilkStatus (+10 more)

### Community 32 - "Entities/Reproduction: SyncProtocolRun"
Cohesion: 0.11
Nodes (18): Inseminator, CertificateNo, FullName, Phone, SyncProtocol, Description, Name, Steps (+10 more)

### Community 33 - "Entities/Stock: StockItem"
Cohesion: 0.11
Nodes (19): StockItem, ActiveIngredient, AmountPerPackage, AntibioticClass, Batches, Bull, BullId, CriticalLevel (+11 more)

### Community 34 - "Business/Common: Permission"
Cohesion: 0.16
Nodes (12): Permission, DeleteAnimals, EditAnimals, EditCustomers, EditRecords, EditVeterinarians, ExitAnimals, ManageSettings (+4 more)

### Community 35 - "Entities/Clinic: Surgery"
Cohesion: 0.11
Nodes (18): Surgery, AnaesthesiaMethod, Animal, AnimalId, AsaClass, Complications, Date, DischargeNote (+10 more)

### Community 36 - "Entities/Enums: LaboratoryEnums.cs"
Cohesion: 0.11
Nodes (17): IncomingResultStatus, Approved, Pending, Rejected, LabAgeGroup, Adult, Young, LabSource (+9 more)

### Community 37 - "Entities/Field: FieldSettings"
Cohesion: 0.11
Nodes (18): FieldSettings, AverageSpeedKmh, BiosecurityExtraMinutes, CareMinutes, CheckupMinutes, ClinicLatitude, ClinicLongitude, CollectionMinutes (+10 more)

### Community 38 - "Entities/Finance: AccountEntry"
Cohesion: 0.11
Nodes (18): AccountEntry, Amount, CollectedByUser, CollectedByUserId, Customer, CustomerId, Date, Description (+10 more)

### Community 39 - "Entities/Reproduction: SyncProtocolTask"
Cohesion: 0.11
Nodes (18): SyncProtocolTask, CompletedOn, Date, Day, Description, Dose, IsCompleted, IsInsemination (+10 more)

### Community 40 - "Entities/Stock: StockBatch"
Cohesion: 0.12
Nodes (17): NitrogenTank, CanisterCount, LastFilledOn, Location, Name, StockBatch, Amount, Canister (+9 more)

### Community 41 - "Entities/Animals: DateOnly"
Cohesion: 0.20
Nodes (5): Cattle, IsDairy, LactationNo, Use, SmallRuminant

### Community 42 - "Entities/People: VeterinarianWorkingHour"
Cohesion: 0.13
Nodes (12): VeterinarianLeave, EndsAt, Reason, StartsAt, Veterinarian, VeterinarianId, VeterinarianWorkingHour, Day (+4 more)

### Community 43 - "Business/Common: ServiceBase"
Cohesion: 0.18
Nodes (7): ServiceBase, CurrentUserId, Now, Today, Units, User, ServiceContext

### Community 45 - "DataAccess/Configurations: FinanceConfigurations.cs"
Cohesion: 0.17
Nodes (5): AccountEntryConfiguration, ChequeNoteConfiguration, ExpenseConfiguration, PaymentAllocationConfiguration, ServicePriceConfiguration

### Community 46 - "Business/Common: Result"
Cohesion: 0.18
Nodes (6): Result, Result, Value, FieldErrors, IsSuccess, Message

### Community 47 - "DataAccess/Configurations: StockConfigurations.cs"
Cohesion: 0.17
Nodes (5): NitrogenTankConfiguration, StockBatchConfiguration, StockItemConfiguration, StockMovementConfiguration, StockWithdrawalPeriodConfiguration

### Community 48 - "Entities/Animals: ExoticAnimal"
Cohesion: 0.12
Nodes (15): ExoticAnimal, CitesDocumentNo, Class, IsBirthDateEstimated, IsFoodAnimal, IsForFood, IsPetvetRegistered, PetvetRegisteredOn (+7 more)

### Community 49 - "Entities/Animals: Pet"
Cohesion: 0.12
Nodes (16): Pet, Allergies, BehaviourNote, ChronicDiseases, Diet, IsNeutered, IsPetvetRegistered, LivingArea (+8 more)

### Community 50 - "Entities/Animals: PoultryFlock"
Cohesion: 0.12
Nodes (14): PoultryFlock, BatchNo, CurrentCount, EnteredOn, EntryAgeDays, HeadCount, House, InitialCount (+6 more)

### Community 51 - "Entities/Animals: RegisteredAnimal"
Cohesion: 0.12
Nodes (13): RegisteredAnimal, Breed, BreedId, ExitedOn, ExitReason, Farm, FarmId, HeadCount (+5 more)

### Community 52 - "Entities/Enums: SurgeryType"
Cohesion: 0.12
Nodes (15): ConsentTemplate, RiskText, SurgeryType, Type, ConsentType, Hospitalization, Surgery, SurgeryType (+7 more)

### Community 53 - "Entities/Field: FieldTask"
Cohesion: 0.12
Nodes (16): FieldTask, Animal, Biosecurity, Description, EstimatedMinutes, Farm, FarmId, FieldPlan (+8 more)

### Community 54 - "Entities/Preventive: PreventiveApplication"
Cohesion: 0.12
Nodes (16): PreventiveApplication, Animal, AnimalId, BulkApplication, BulkApplicationId, Date, Dose, LotNo (+8 more)

### Community 56 - "Business: .AddVetNexus()"
Cohesion: 0.18
Nodes (4): VetNexus.Business, DatabaseInitializer, IDatabaseInitializer, ServiceRegistration

### Community 57 - "DataAccess: VetNexusDbContext"
Cohesion: 0.20
Nodes (3): DesignTimeDbContextFactory, DatabaseSeeder, VetNexusDbContext

### Community 58 - "Entities/Laboratory: IncomingResult"
Cohesion: 0.13
Nodes (15): IncomingResult, DeviceProfileName, FileName, LabFile, LabFileId, MatchConfidence, MatchReason, ParsedJson (+7 more)

### Community 59 - "DataAccess/Repositories: VetNexus.Entities"
Cohesion: 0.19
Nodes (4): VetNexus.DataAccess.Repositories, VetNexus.Entities, VetNexus.Tests, VetNexus.Tests.Infrastructure

### Community 61 - "Entities/Clinic: Appointment"
Cohesion: 0.14
Nodes (14): Appointment, Animal, AnimalId, CancelReason, Complaint, Customer, CustomerId, EndsAt (+6 more)

### Community 62 - "Entities/People: Farm"
Cohesion: 0.14
Nodes (14): Farm, Animals, Customer, CustomerId, District, FarmNo, Latitude, Longitude (+6 more)

### Community 63 - "docs: docs/MIMARI.md"
Cohesion: 0.18
Nodes (7): Dikkat edilecekler, 10. Bilinçli farklar, 12. Yapay zeka, 1. Teknolojiler, 5. Navigasyon, 8. Hata yönetimi, 9. Modül uygulama sırası

### Community 64 - "Entities/Animals: ExoticAssessment"
Cohesion: 0.15
Nodes (13): ExoticAssessment, Animal, AnimalId, BeakCondition, Date, DentalCondition, FeatherCondition, NailCondition (+5 more)

### Community 65 - "Entities/Clinic: DischargeInstruction"
Cohesion: 0.15
Nodes (13): DischargeInstruction, Animal, AnimalId, ApprovedAt, ApprovedByVeterinarian, ApprovedByVeterinarianId, CheckupDate, Customer (+5 more)

### Community 66 - "Entities/Common: BaseEntity"
Cohesion: 0.26
Nodes (12): BaseEntity, CreatedAt, Id, IsDeleted, RowVersion, UpdatedAt, ISoftDelete, IsDeleted (+4 more)

### Community 67 - "Entities/Enums: SampleType"
Cohesion: 0.15
Nodes (13): SampleType, ArterialBlood, Blood, Feces, Milk, NasalSwab, Other, Plasma (+5 more)

### Community 68 - "Entities/Finance: Expense"
Cohesion: 0.15
Nodes (13): ExpenseCategory, Fuel, Medicine, Other, Rent, Staff, Expense, Amount (+5 more)

### Community 69 - "Entities/People: Veterinarian"
Cohesion: 0.15
Nodes (13): Veterinarian, CalendarColor, DailyWorkMinutes, DiplomaNo, Email, FirstName, FullName, LastName (+5 more)

### Community 70 - "Entities/Preventive: BulkApplication"
Cohesion: 0.15
Nodes (13): BulkApplication, AnimalCount, Date, Farm, FarmId, IsUndone, Procedure, ProcedureId (+5 more)

### Community 71 - "Entities/Stock: StockMovement"
Cohesion: 0.15
Nodes (13): StockMovement, Amount, Date, Description, SourceId, SourceType, StockBatch, StockBatchId (+5 more)

### Community 72 - "Entities/Animals: MilkMeasurement"
Cohesion: 0.17
Nodes (11): MilkMeasurement, Animal, AnimalId, Date, Litres, Session, PoultryDeath, Count (+3 more)

### Community 73 - "Entities/Animals: CareCondition"
Cohesion: 0.17
Nodes (12): CareCondition, Animal, AnimalId, CoolZoneCelsius, Date, Diet, EnclosureSize, HasUvbLamp (+4 more)

### Community 74 - "Entities/Finance: ChequeNote"
Cohesion: 0.17
Nodes (12): ChequeNote, Amount, BankOrDebtor, Customer, CustomerId, DueDate, PaymentEntry, PaymentEntryId (+4 more)

### Community 75 - "UI/Common: DataGrid"
Cohesion: 0.23
Nodes (3): DataGrid, RowColor, RowCount

### Community 77 - "Entities/Animals: Breed"
Cohesion: 0.18
Nodes (11): Breed, CautionNote, IsLocalBreed, Kind, Name, Size, BreedSize, Giant (+3 more)

### Community 78 - "Entities/Animals: MoltRecord"
Cohesion: 0.18
Nodes (10): ExoticSettings, SmallVolumeThresholdMl, UvbChangeIntervalDays, WeightLossThresholdPercent, MoltRecord, Animal, AnimalId, Date (+2 more)

### Community 79 - "Entities/Enums: ProcedureType"
Cohesion: 0.18
Nodes (10): ProcedureType, Care, Checkup, Parasite, Screening, Vaccine, ProductType, Antiparasitic (+2 more)

### Community 80 - "Entities/Reproduction: SyncProtocolStep"
Cohesion: 0.18
Nodes (11): SyncProtocolStep, Day, Description, Dose, IsInsemination, Order, Protocol, ProtocolId (+3 more)

### Community 81 - "docs: docs/ILERLEME.md"
Cohesion: 0.18
Nodes (10): Adım 1, Adım 2, Adım 3, Adım 4, Adım kayıtları, Bilinen sorunlar / açık konular, Durum, Hazırlık (+2 more)

### Community 82 - "Entities/Enums: AnimalGroup"
Cohesion: 0.20
Nodes (8): AnimalGroup, Cattle, Exotic, Horse, Pet, Poultry, SmallRuminant, AnimalKindExtensions

### Community 83 - "Entities/Enums: AnimalKind"
Cohesion: 0.20
Nodes (9): AnimalKind, Cat, Cattle, Chicken, Dog, Exotic, Goat, Horse (+1 more)

### Community 84 - "Entities/Enums: system_componentmodel"
Cohesion: 0.20
Nodes (5): StockType, Consumable, Medicine, Semen, Vaccine

### Community 85 - "Entities/Enums: ServiceType"
Cohesion: 0.20
Nodes (10): ServiceType, Examination, Hospitalization, Insemination, LabTest, Other, Parasite, Preventive (+2 more)

### Community 86 - "Entities/Enums: LabPanel"
Cohesion: 0.20
Nodes (10): PanelType, Biochemistry, BloodGasElectrolyte, Custom, Hemogram, LabPanel, Name, Parameters (+2 more)

### Community 87 - "Entities/Laboratory: LabParameter"
Cohesion: 0.20
Nodes (10): LabParameter, Code, Decimals, Name, Panel, PanelId, ReferenceRanges, SortOrder (+2 more)

### Community 88 - "Entities/Laboratory: LabReferenceRange"
Cohesion: 0.20
Nodes (10): LabReferenceRange, AgeGroup, CriticalHigh, CriticalLow, High, Kind, Low, Parameter (+2 more)

### Community 89 - "Entities/Laboratory: Sample"
Cohesion: 0.20
Nodes (10): Sample, Animal, AnimalId, CollectedAt, Panel, PanelId, SampleNo, Type (+2 more)

### Community 90 - ".: LabCatalogData"
Cohesion: 0.25
Nodes (3): LabCatalogData, P, R

### Community 92 - "Entities/Clinic: Hospitalization"
Cohesion: 0.22
Nodes (9): Hospitalization, AdmittedAt, Animal, AnimalId, CageNo, DischargedAt, Notes, Veterinarian (+1 more)

### Community 93 - "Entities/Clinic: HospitalizationNote"
Cohesion: 0.22
Nodes (9): HospitalizationNote, Date, GivenMedicines, Hospitalization, HospitalizationId, Note, Temperature, Veterinarian (+1 more)

### Community 94 - "Entities/Enums: FieldEnums.cs"
Cohesion: 0.22
Nodes (8): BiosecurityClass, Clean, Monitored, Suspicious, FieldTaskStatus, Completed, Pending, Postponed

### Community 95 - "Entities/Enums: FinanceEnums.cs"
Cohesion: 0.22
Nodes (8): ChequeStatus, Bounced, Collected, InPortfolio, EntryType, Debt, Payment, Reversal

### Community 96 - "Entities/Enums: Role"
Cohesion: 0.25
Nodes (5): Role, Administrator, Farmer, Secretary, Veterinarian

### Community 97 - "Entities/Field: FieldPlan"
Cohesion: 0.22
Nodes (8): FieldPlan, Date, SeparateSuspiciousTour, Tasks, TotalKm, TotalMinutes, Veterinarian, VeterinarianId

### Community 98 - "Entities/People: User"
Cohesion: 0.22
Nodes (9): User, Customer, CustomerId, LastLoginAt, PasswordHash, Role, UserName, Veterinarian (+1 more)

### Community 101 - "Entities/Enums: AnimalTypes.cs"
Cohesion: 0.25
Nodes (7): Horse, Use, HorseUse, Breeding, Farming, Racing, Riding

### Community 102 - "Entities/Animals: ExoticSpecies"
Cohesion: 0.25
Nodes (8): ExoticSpecies, CanBeFoodAnimal, Class, IsCitesListed, Name, RequiresPetvet, SortOrder, Tracking

### Community 103 - "Entities/Clinic: ExaminationPrescription"
Cohesion: 0.25
Nodes (8): ExaminationPrescription, Days, Dose, Examination, ExaminationId, Product, ProductId, Route

### Community 104 - "Entities/Enums: StockMovementType"
Cohesion: 0.25
Nodes (8): StockMovementType, Application, CountAdjustment, Disposal, Entry, Return, Sale, Waste

### Community 105 - "Entities/Finance: PaymentAllocation"
Cohesion: 0.25
Nodes (7): PaymentAllocation, Amount, DebtEntry, DebtEntryId, PaymentEntry, PaymentEntryId, SourceTypes

### Community 106 - "Entities/Preventive: Product"
Cohesion: 0.25
Nodes (7): Product, ActiveIngredient, ForbiddenInPregnancy, Manufacturer, Name, Type, Unit

### Community 107 - "Entities/Reproduction: InseminationSettings"
Cohesion: 0.25
Nodes (8): InseminationSettings, CheckMaxDay, CheckMinDay, EstrusRecheckDay, NitrogenRefillIntervalDays, NitrogenWarningDays, WindowMaxHours, WindowMinHours

### Community 108 - "Entities/Reproduction: ReproductionParameter"
Cohesion: 0.25
Nodes (8): ReproductionParameter, CheckMaxDays, CheckMinDays, DryOffDays, EstrusCycleDays, GestationDays, Kind, PostpartumWaitDays

### Community 109 - "Tests/Infrastructure: TestDatabase"
Cohesion: 0.29
Nodes (3): DatabaseCollection, TestDatabase, Services

### Community 110 - "Business/Common: DateTime"
Cohesion: 0.38
Nodes (5): IClock, Now, Today, SystemClock, Now

### Community 111 - "Entities/Animals: WeightMeasurement"
Cohesion: 0.29
Nodes (7): WeightMeasurement, Animal, AnimalId, Date, Kilograms, Veterinarian, VeterinarianId

### Community 112 - "Entities/Enums: AdministrationRoute"
Cohesion: 0.29
Nodes (7): AdministrationRoute, DrinkingWater, IM, Intramammary, IV, Oral, SC

### Community 113 - "Entities/Enums: LabFlag"
Cohesion: 0.29
Nodes (7): LabFlag, CriticalHigh, CriticalLow, High, Low, NoReference, Normal

### Community 114 - "Entities/Enums: FarmType"
Cohesion: 0.29
Nodes (6): FarmType, Cattle, HorseFarm, Mixed, Poultry, SmallRuminant

### Community 115 - "Entities/Enums: RuleType"
Cohesion: 0.29
Nodes (7): RuleType, AgeBased, Campaign, EventBased, Manual, Periodic, Seasonal

### Community 116 - "Entities/Enums: ReproductionEventType"
Cohesion: 0.29
Nodes (7): ReproductionEventType, Abortion, Birth, DryOff, Estrus, Insemination, PregnancyCheck

### Community 117 - "Entities/Finance: ServicePrice"
Cohesion: 0.29
Nodes (7): ServicePrice, AnimalGroup, Procedure, ProcedureId, Service, UnitPrice, ValidFrom

### Community 118 - "Entities/Reproduction: Bull"
Cohesion: 0.29
Nodes (7): Bull, BreedName, Kind, Name, Note, ProductionCentre, RegistryNo

### Community 119 - "Entities/Stock: StockWithdrawalPeriod"
Cohesion: 0.29
Nodes (7): StockWithdrawalPeriod, EggDays, Kind, MeatDays, MilkDays, StockItem, StockItemId

### Community 121 - "UI/Common: Navigation.cs"
Cohesion: 0.33
Nodes (3): MenuEntry, MenuGroup, Navigation

### Community 122 - "Entities/Enums: ExitReason"
Cohesion: 0.33
Nodes (6): ExitReason, Death, Lost, Sale, Slaughter, Transfer

### Community 123 - "Entities/Enums: ExoticTracking"
Cohesion: 0.33
Nodes (6): ExoticTracking, DentalCheck, FeatherBeakNail, Hibernation, Molting, None

### Community 124 - "Entities/Enums: FieldTaskType"
Cohesion: 0.33
Nodes (6): FieldTaskType, Appointment, Collection, Preventive, Reproduction, Surveillance

### Community 125 - "Entities/Enums: PaymentMethod"
Cohesion: 0.33
Nodes (6): PaymentMethod, Card, Cash, Cheque, PromissoryNote, Transfer

### Community 126 - "Entities/Enums: StockUnit"
Cohesion: 0.33
Nodes (6): StockUnit, Dose, Gram, Ml, Piece, Straw

### Community 127 - "Entities/Laboratory: LabFile"
Cohesion: 0.33
Nodes (6): LabFile, Content, ContentHash, ContentType, Name, UploadedAt

## Knowledge Gaps
- **1074 isolated node(s):** `Now`, `Today`, `Now`, `EditRecords`, `EditAnimals` (+1069 more)
  These have ≤1 connection - possible missing edges or undocumented components. (Counts symbols only; 1145 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **11 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `BaseEntity` connect `Entities/Common: BaseEntity` to `Entities/Messaging: OutgoingMessage`, `Entities/Reproduction: ReproductionRecord`, `Entities/Clinic: TestResult`, `Entities/People: Customer`, `Entities/Preventive: PreventiveProcedure`, `DataAccess/Seed: Guid`, `Entities/Clinic: Treatment`, `Entities/Laboratory: DeviceProfile`, `Entities/Clinic: ConsentForm`, `Entities/Clinic: Examination`, `Entities/Clinic: LabValue`, `Entities/Reproduction: SyncProtocolRun`, `Entities/Stock: StockItem`, `Entities/Clinic: Surgery`, `Entities/Field: FieldSettings`, `Entities/Finance: AccountEntry`, `Entities/Reproduction: SyncProtocolTask`, `Entities/Stock: StockBatch`, `Entities/People: VeterinarianWorkingHour`, `Entities/Animals: RegisteredAnimal`, `Entities/Enums: SurgeryType`, `Entities/Field: FieldTask`, `Entities/Preventive: PreventiveApplication`, `Entities/Laboratory: IncomingResult`, `Entities/Clinic: Appointment`, `Entities/People: Farm`, `Entities/Animals: ExoticAssessment`, `Entities/Clinic: DischargeInstruction`, `Entities/Finance: Expense`, `Entities/People: Veterinarian`, `Entities/Preventive: BulkApplication`, `Entities/Stock: StockMovement`, `Entities/Animals: MilkMeasurement`, `Entities/Animals: CareCondition`, `Entities/Finance: ChequeNote`, `Entities/Animals: Breed`, `Entities/Animals: MoltRecord`, `Entities/Reproduction: SyncProtocolStep`, `Entities/Enums: LabPanel`, `Entities/Laboratory: LabParameter`, `Entities/Laboratory: LabReferenceRange`, `Entities/Laboratory: Sample`, `Entities/Clinic: Hospitalization`, `Entities/Clinic: HospitalizationNote`, `Entities/Field: FieldPlan`, `Entities/People: User`, `Entities/Animals: ExoticSpecies`, `Entities/Clinic: ExaminationPrescription`, `Entities/Finance: PaymentAllocation`, `Entities/Preventive: Product`, `Entities/Reproduction: InseminationSettings`, `Entities/Reproduction: ReproductionParameter`, `Business/Common: DateTime`, `Entities/Animals: WeightMeasurement`, `Entities/Finance: ServicePrice`, `Entities/Reproduction: Bull`, `Entities/Stock: StockWithdrawalPeriod`, `Entities/Laboratory: LabFile`?**
  _High betweenness centrality (0.174) - this node is a cross-community bridge._
- **What connects `Now`, `Today`, `Now` to the rest of the system?**
  _1074 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `DataAccess/Configurations: EntityConfiguration` be split into smaller, more focused modules?**
  _Cohesion score 0.06956521739130435 - nodes in this community are weakly interconnected._
- **Why does `OOP kavramları nerede` connect `Business/Identity: OOP kavramları nerede` to `DataAccess/Configurations: EntityConfiguration`, `DataAccess/Repositories: IUnitOfWork`, `Business/Common: Permission`, `UI/Common: Inputs.cs`, `UI/Common: ModulePage`, `DataAccess/Configurations: 11. Şema sapmaları`, `Business/Common: ServiceBase`, `DataAccess/Configurations: PeopleConfigurations.cs`, `UI: MainForm`, `docs: docs/MIMARI.md`?**
  _High betweenness centrality (0.156) - this node is a cross-community bridge._
- **Should `DataAccess/Repositories: IUnitOfWork` be split into smaller, more focused modules?**
  _Cohesion score 0.0824524312896406 - nodes in this community are weakly interconnected._
- **Why does `ServiceBase` connect `Business/Common: ServiceBase` to `Business/Common: Permission`, `Entities/Animals: DateOnly`, `Business/Common: DateTime`, `Business/Identity: OOP kavramları nerede`, `DataAccess/Seed: Guid`?**
  _High betweenness centrality (0.120) - this node is a cross-community bridge._
- **Should `UI/Common: Inputs.cs` be split into smaller, more focused modules?**
  _Cohesion score 0.06282051282051282 - nodes in this community are weakly interconnected._