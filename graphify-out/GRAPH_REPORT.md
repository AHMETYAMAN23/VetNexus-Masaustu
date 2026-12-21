# Graph Report - desktop + docs  (2026-12-21)

## Corpus Check
- Corpus is ~39,129 words - fits in a single context window. You may not need a graph.

## Summary
- 2101 nodes · 3772 edges · 142 communities (128 shown, 14 thin omitted)
- Extraction: 94% EXTRACTED · 6% INFERRED · 0% AMBIGUOUS · INFERRED: 239 edges (avg confidence: 0.85)
- Token cost: 0 input · 0 output

## Community Hubs (Navigation)
- DataAccess/Configurations: EntityTypeBuilder
- DataAccess/Configurations: AnimalConfigurations.cs
- UI/Common: VeterinariansPage
- Entities/Messaging: OutgoingMessage
- UI/Common: devexpress_xtraeditors
- DataAccess/Configurations: EntityConfiguration
- Business/People: Guid
- docs: docs/ANALIZ.md
- UI: VetNexus.UI
- Entities/Reproduction: ReproductionRecord
- UI/Common: EditDialog
- Tests: VeterinarianServiceTests
- DataAccess/Configurations: OOP kavramları nerede
- Entities/Clinic: TestResult
- Entities/People: Customer
- Entities/Preventive: PreventiveProcedure
- DataAccess/Configurations: ReproductionConfigurations.cs
- DataAccess/Seed: DemoDataBuilder
- Entities/Animals: Animal
- Entities/Animals: ExoticAnimal
- Entities/Animals: RegisteredAnimal
- Entities/Clinic: Treatment
- Entities/Laboratory: DeviceProfile
- UI: MainForm
- Business/Common: ServiceBase
- Entities/Animals: WeightMeasurement
- Entities/Enums: ReproductionEnums.cs
- Entities/People: WorkScheduleDialog
- Entities/Clinic: ConsentForm
- Entities/Enums: AnimalEnums.cs
- DataAccess/Configurations: VetNexus.DataAccess.Configurations
- docs: docs/MIMARI.md
- Entities/People: Veterinarian
- DataAccess/Configurations: List
- .: VeterinarianLeavesDialog
- docs: docs/ILERLEME.md
- Entities/Reproduction: SyncProtocolRun
- Entities/Stock: StockItem
- DataAccess/Repositories: IRepository
- Business/Common: Permission
- Business/Common: Result
- Entities/Clinic: Surgery
- Entities/Field: FieldSettings
- Entities/Finance: AccountEntry
- Entities/Reproduction: SyncProtocolTask
- Entities/Stock: StockBatch
- UI/Common: DataGrid
- Entities/Enums: LaboratoryEnums.cs
- Entities/Common: BaseEntity
- DataAccess: .SeedCatalog()
- Business/Common: Validator
- DataAccess/Configurations: StockConfigurations.cs
- Entities/Animals: Pet
- Entities/Animals: PoultryFlock
- Entities/Field: FieldTask
- Entities/Preventive: PreventiveApplication
- DataAccess/Configurations: ExtraCatalogData
- Entities/Animals: DateOnly
- Entities/Laboratory: IncomingResult
- Entities/Laboratory: Sample
- Entities/People: Farm
- UI/Common: TurkishLocalizer.cs
- Tests: VetNexus.Entities
- Entities/Clinic: Appointment
- Entities/Clinic: Examination
- Entities/Clinic: LabValue
- Entities/People: User
- DataAccess/Configurations: PreventiveConfigurations.cs
- Business/Common: Formatting
- UI/Common: .Error()
- Entities/Animals: ExoticAssessment
- Entities/Clinic: DischargeInstruction
- Entities/Enums: SampleType
- Entities/Finance: Expense
- Entities/Preventive: BulkApplication
- Entities/Stock: StockMovement
- Tests/Infrastructure: ServiceTest
- Entities/Animals: CareCondition
- Entities/Enums: StockUnit
- Entities/Finance: ChequeNote
- DataAccess/Seed: .ExoticProcedures()
- UI/Common: Inputs.cs
- Business/People: VeterinarianForm
- Entities/Animals: Breed
- Entities/Animals: MoltRecord
- Entities/Enums: system_componentmodel
- Entities/Reproduction: SyncProtocolStep
- UI/Common: Choice
- Business/Common: DateTime
- DataAccess/Configurations: FieldConfigurations.cs
- Entities/Clinic: AntibioticSusceptibility
- Entities/Enums: AnimalGroup
- Entities/Enums: AnimalKind
- Entities/Enums: TestType
- Entities/Enums: ServiceType
- Entities/Laboratory: LabParameter
- Entities/Laboratory: LabReferenceRange
- Business: DatabaseInitializer
- DataAccess/Repositories: IUnitOfWork
- DataAccess/Repositories: UnitOfWork
- Entities/Clinic: Hospitalization
- Entities/Clinic: HospitalizationNote
- Entities/Enums: FinanceEnums.cs
- Entities/Field: FieldPlan
- .: EnumText.cs
- Entities/Clinic: ExaminationPrescription
- Entities/Clinic: Inpatient.cs
- Entities/Enums: ClinicEnums.cs
- Entities/Enums: SurgeryType
- Entities/Enums: StockMovementType
- Entities/Finance: PaymentAllocation
- Entities/Preventive: Product
- Entities/Reproduction: InseminationSettings
- Entities/Reproduction: ReproductionParameter
- Tests/Infrastructure: TestDatabase
- DataAccess: VetNexus.DataAccess
- DataAccess/Seed: VetNexus.DataAccess.Seed
- Entities/Enums: AdministrationRoute
- Entities/Enums: LabFlag
- Entities/Enums: RuleType
- Entities/Enums: ReproductionEventType
- Entities/Finance: ServicePrice
- Entities/Reproduction: Bull
- Entities/Stock: StockWithdrawalPeriod
- Entities/Clinic: Examinations.cs
- Entities/Enums: ExoticTracking
- Entities/Enums: AppointmentStatus
- Entities/Enums: FieldTaskType
- Entities/Enums: PaymentMethod
- Entities/Enums: MatchConfidence
- Entities/Enums: FarmType
- Entities/Enums: ProcedureType
- Entities/Laboratory: LabFile
- .: .AddDataAccess()
- Entities/Common: SequentialGuid.cs
- Entities/Enums: PreventiveEnums.cs
- desktop: desktop/README.md
- DataAccess/Configurations: .ExoticSpecies()
- Entities/Enums: Urgency
- DataAccess/Configurations: MoltRecordConfiguration
- DataAccess/Configurations: PoultryDeathConfiguration

## God Nodes (most connected - your core abstractions)
1. `BaseEntity` - 77 edges
2. `EntityConfiguration` - 74 edges
3. `PreventiveProcedure` - 49 edges
4. `ReproductionRecord` - 47 edges
5. `DemoDataBuilder` - 43 edges
6. `Animal` - 43 edges
7. `TestResult` - 42 edges
8. `Veterinarian` - 41 edges
9. `RegisteredAnimal` - 38 edges
10. `VetNexus.Entities` - 36 edges

## Surprising Connections (you probably didn't know these)
- `11. Şema sapmaları` --references--> `Kind`  [EXTRACTED]
  docs/MIMARI.md → desktop/VetNexus.Entities/Animals/AnimalRecords.cs
- `8. Hata yönetimi` --references--> `GlobalExceptionHandler`  [EXTRACTED]
  docs/MIMARI.md → desktop/VetNexus.UI/Common/GlobalExceptionHandler.cs
- `Adım 5` --references--> `Permissions`  [EXTRACTED]
  docs/ILERLEME.md → desktop/VetNexus.Business/Common/Permission.cs
- `OOP kavramları nerede` --references--> `CurrentUser`  [EXTRACTED]
  docs/FOY_UYUM.md → desktop/VetNexus.Business/Common/Session.cs
- `OOP kavramları nerede` --references--> `AuthService`  [EXTRACTED]
  docs/FOY_UYUM.md → desktop/VetNexus.Business/Identity/AuthService.cs

## Import Cycles
- None detected.

## Communities (142 total, 14 thin omitted)

### Community 0 - "DataAccess/Configurations: EntityTypeBuilder"
Cohesion: 0.07
Nodes (14): CareConditionConfiguration, AntibioticSusceptibilityConfiguration, AppointmentConfiguration, ConsentFormConfiguration, CriticalAntibioticConfiguration, DischargeInstructionConfiguration, ExaminationConfiguration, ExaminationPrescriptionConfiguration (+6 more)

### Community 1 - "DataAccess/Configurations: AnimalConfigurations.cs"
Cohesion: 0.08
Nodes (17): AnimalConfiguration, CattleConfiguration, ExoticAnimalConfiguration, ExoticAssessmentConfiguration, ExoticSettingsConfiguration, HorseConfiguration, MilkMeasurementConfiguration, PetConfiguration (+9 more)

### Community 2 - "UI/Common: VeterinariansPage"
Cohesion: 0.12
Nodes (4): ModulePage, Body, Toolbar, VeterinariansPage

### Community 3 - "Entities/Messaging: OutgoingMessage"
Cohesion: 0.06
Nodes (32): MessageChannel, Sms, WhatsApp, MessageStatus, Failed, NoConsent, Queued, Sent (+24 more)

### Community 4 - "UI/Common: devexpress_xtraeditors"
Cohesion: 0.08
Nodes (9): VetNexus.UI.Modules.People, VetNexus.UI.Forms, VetNexus.Business.People, VetNexus.Business.Identity, VetNexus.UI.Common, ButtonKind, Danger, Primary (+1 more)

### Community 5 - "DataAccess/Configurations: EntityConfiguration"
Cohesion: 0.09
Nodes (11): EntityConfiguration, DeviceColumnMappingConfiguration, DeviceProfileConfiguration, IncomingResultConfiguration, LabFileConfiguration, LabPanelConfiguration, LabParameterConfiguration, LabReferenceRangeConfiguration (+3 more)

### Community 6 - "Business/People: Guid"
Cohesion: 0.16
Nodes (6): LeaveRow, VeterinarianRow, DailyWorkHours, Status, IVeterinarianService, VeterinarianService

### Community 7 - "docs: docs/ANALIZ.md"
Cohesion: 0.06
Nodes (32): 1. Uygulamanın amacı, 2. Kullanıcı rolleri ve yetkileri, 3.10 Mesajlaşma, 3.11 Laboratuvar, 3.12 Ortak / sistem, 3.13 Enum listesi, 3.1 Kişiler, 3.2 İşletme (+24 more)

### Community 8 - "UI: VetNexus.UI"
Cohesion: 0.08
Nodes (30): VetNexus.Business, net8.0, Microsoft.NET.Sdk, VetNexus.DataAccess, net8.0, Microsoft.EntityFrameworkCore.Design (8.0.22), Microsoft.NET.Sdk, VetNexus.Entities (+22 more)

### Community 9 - "Entities/Reproduction: ReproductionRecord"
Cohesion: 0.07
Nodes (29): ReproductionRecord, Animal, AnimalId, BirthEase, Bull, BullId, Date, EstrusAt (+21 more)

### Community 10 - "UI/Common: EditDialog"
Cohesion: 0.12
Nodes (5): EditDialog, FullWidth, SuccessMessage, Theme, LoginForm

### Community 11 - "Tests: VeterinarianServiceTests"
Cohesion: 0.22
Nodes (5): IAuthService, AuthServiceTests, Auth, VeterinarianServiceTests, Service

### Community 12 - "DataAccess/Configurations: OOP kavramları nerede"
Cohesion: 0.11
Nodes (9): CompanyCustomerConfiguration, CustomerConfiguration, FarmConfiguration, PersonCustomerConfiguration, UserConfiguration, VeterinarianConfiguration, VeterinarianLeaveConfiguration, VeterinarianWorkingHourConfiguration (+1 more)

### Community 13 - "Entities/Clinic: TestResult"
Cohesion: 0.08
Nodes (26): TestResult, Animal, AnimalId, AttachmentPath, CollectedAt, Date, DeviceName, Examination (+18 more)

### Community 14 - "Entities/People: Customer"
Cohesion: 0.08
Nodes (25): CompanyCustomer, ContactPerson, DisplayName, IdentityNo, TaxNo, TaxOffice, Title, Customer (+17 more)

### Community 15 - "Entities/Preventive: PreventiveProcedure"
Cohesion: 0.08
Nodes (26): PreventiveProcedure, DairyCondition, DayOffset, DaysBetweenDoses, DefaultProduct, DefaultProductId, DoseNo, EndMonth (+18 more)

### Community 16 - "DataAccess/Configurations: ReproductionConfigurations.cs"
Cohesion: 0.11
Nodes (8): BullConfiguration, InseminationSettingsConfiguration, InseminatorConfiguration, ReproductionRecordConfiguration, SyncProtocolConfiguration, SyncProtocolRunConfiguration, SyncProtocolStepConfiguration, SyncProtocolTaskConfiguration

### Community 18 - "Entities/Animals: Animal"
Cohesion: 0.08
Nodes (23): Horse, Use, SmallRuminant, Animal, BirthDate, Color, DeathCause, EarTag (+15 more)

### Community 19 - "Entities/Animals: ExoticAnimal"
Cohesion: 0.09
Nodes (23): ExoticAnimal, CitesDocumentNo, Class, IsBirthDateEstimated, IsFoodAnimal, IsForFood, IsPetvetRegistered, PetvetRegisteredOn (+15 more)

### Community 20 - "Entities/Animals: RegisteredAnimal"
Cohesion: 0.08
Nodes (19): RegisteredAnimal, Breed, BreedId, ExitedOn, ExitReason, Farm, FarmId, HeadCount (+11 more)

### Community 21 - "Entities/Clinic: Treatment"
Cohesion: 0.09
Nodes (23): Treatment, Animal, AnimalId, Days, Diagnosis, Dose, DoseUnit, EggWithdrawalEnd (+15 more)

### Community 22 - "Entities/Laboratory: DeviceProfile"
Cohesion: 0.09
Nodes (22): DeviceColumnMapping, Column, ParameterCode, Profile, ProfileId, DeviceProfile, DateColumn, DeviceName (+14 more)

### Community 23 - "UI: MainForm"
Cohesion: 0.15
Nodes (6): VetNexus.UI, GlobalExceptionHandler, MainForm, IsLogout, MissingSettingException, Program

### Community 24 - "Business/Common: ServiceBase"
Cohesion: 0.15
Nodes (7): ServiceBase, CurrentUserId, Now, Today, Units, User, ServiceContext

### Community 25 - "Entities/Animals: WeightMeasurement"
Cohesion: 0.09
Nodes (21): MilkMeasurement, Animal, AnimalId, Date, Litres, Session, PoultryDeath, Count (+13 more)

### Community 26 - "Entities/Enums: ReproductionEnums.cs"
Cohesion: 0.09
Nodes (21): BirthEase, Assisted, Difficult, Easy, EstrusDetectionMethod, Observation, Pedometer, TailPaint (+13 more)

### Community 27 - "Entities/People: WorkScheduleDialog"
Cohesion: 0.15
Nodes (10): WorkingHours, WorkSchedule, VeterinarianWorkingHour, Day, EndsAt, StartsAt, Veterinarian, VeterinarianId (+2 more)

### Community 28 - "Entities/Clinic: ConsentForm"
Cohesion: 0.10
Nodes (21): ConsentForm, AnaesthesiaApproved, Animal, AnimalId, Customer, CustomerId, EstimatedFeeMax, EstimatedFeeMin (+13 more)

### Community 29 - "Entities/Enums: AnimalEnums.cs"
Cohesion: 0.10
Nodes (20): CattleUse, Beef, Combined, Dairy, HorseUse, Breeding, Farming, Racing (+12 more)

### Community 30 - "DataAccess/Configurations: VetNexus.DataAccess.Configurations"
Cohesion: 0.14
Nodes (6): VetNexus.DataAccess.Configurations, AccountEntryConfiguration, ChequeNoteConfiguration, ExpenseConfiguration, PaymentAllocationConfiguration, OutgoingMessageConfiguration

### Community 31 - "docs: docs/MIMARI.md"
Cohesion: 0.11
Nodes (12): Permissions, CurrentUser, MenuEntry, MenuGroup, Navigation, 9. Web'e özgü kısımlar ve masaüstü karşılıkları, 10. Bilinçli farklar, 12. Yapay zeka (+4 more)

### Community 32 - "Entities/People: Veterinarian"
Cohesion: 0.11
Nodes (19): Veterinarian, CalendarColor, DailyWorkMinutes, DiplomaNo, Email, FirstName, FullName, LastName (+11 more)

### Community 33 - "DataAccess/Configurations: List"
Cohesion: 0.14
Nodes (6): BreedConfiguration, ServicePriceConfiguration, ReproductionParameterConfiguration, CatalogData, CheckList, CheckedValues

### Community 34 - ".: VeterinarianLeavesDialog"
Cohesion: 0.18
Nodes (4): ChangePasswordDialog, VeterinarianDialog, VeterinarianLeavesDialog, 4. Web → masaüstü eşleme

### Community 35 - "docs: docs/ILERLEME.md"
Cohesion: 0.12
Nodes (12): AuthService, Adım 1, Adım 2, Adım 3, Adım 4, Adım 5, Adım kayıtları, Bilinen sorunlar / açık konular (+4 more)

### Community 36 - "Entities/Reproduction: SyncProtocolRun"
Cohesion: 0.11
Nodes (18): Inseminator, CertificateNo, FullName, Phone, SyncProtocol, Description, Name, Steps (+10 more)

### Community 37 - "Entities/Stock: StockItem"
Cohesion: 0.11
Nodes (19): StockItem, ActiveIngredient, AmountPerPackage, AntibioticClass, Batches, Bull, BullId, CriticalLevel (+11 more)

### Community 38 - "DataAccess/Repositories: IRepository"
Cohesion: 0.17
Nodes (3): IRepository, Repository, 2. Solution yapısı

### Community 39 - "Business/Common: Permission"
Cohesion: 0.16
Nodes (12): Permission, DeleteAnimals, EditAnimals, EditCustomers, EditRecords, EditVeterinarians, ExitAnimals, ManageSettings (+4 more)

### Community 40 - "Business/Common: Result"
Cohesion: 0.16
Nodes (6): Result, Result, Value, FieldErrors, IsSuccess, Message

### Community 41 - "Entities/Clinic: Surgery"
Cohesion: 0.11
Nodes (18): Surgery, AnaesthesiaMethod, Animal, AnimalId, AsaClass, Complications, Date, DischargeNote (+10 more)

### Community 42 - "Entities/Field: FieldSettings"
Cohesion: 0.11
Nodes (18): FieldSettings, AverageSpeedKmh, BiosecurityExtraMinutes, CareMinutes, CheckupMinutes, ClinicLatitude, ClinicLongitude, CollectionMinutes (+10 more)

### Community 43 - "Entities/Finance: AccountEntry"
Cohesion: 0.11
Nodes (18): AccountEntry, Amount, CollectedByUser, CollectedByUserId, Customer, CustomerId, Date, Description (+10 more)

### Community 44 - "Entities/Reproduction: SyncProtocolTask"
Cohesion: 0.11
Nodes (18): SyncProtocolTask, CompletedOn, Date, Day, Description, Dose, IsCompleted, IsInsemination (+10 more)

### Community 45 - "Entities/Stock: StockBatch"
Cohesion: 0.12
Nodes (17): NitrogenTank, CanisterCount, LastFilledOn, Location, Name, StockBatch, Amount, Canister (+9 more)

### Community 46 - "UI/Common: DataGrid"
Cohesion: 0.15
Nodes (5): DataGrid, RowColor, RowCount, Dikkat edilecekler, 1. Teknolojiler

### Community 47 - "Entities/Enums: LaboratoryEnums.cs"
Cohesion: 0.12
Nodes (16): IncomingResultStatus, Approved, Pending, Rejected, LabAgeGroup, Adult, Young, LabSource (+8 more)

### Community 48 - "Entities/Common: BaseEntity"
Cohesion: 0.21
Nodes (12): BaseEntity, CreatedAt, Id, IsDeleted, RowVersion, UpdatedAt, ISoftDelete, IsDeleted (+4 more)

### Community 49 - "DataAccess: .SeedCatalog()"
Cohesion: 0.21
Nodes (3): DesignTimeDbContextFactory, DatabaseSeeder, VetNexusDbContext

### Community 51 - "DataAccess/Configurations: StockConfigurations.cs"
Cohesion: 0.17
Nodes (5): NitrogenTankConfiguration, StockBatchConfiguration, StockItemConfiguration, StockMovementConfiguration, StockWithdrawalPeriodConfiguration

### Community 52 - "Entities/Animals: Pet"
Cohesion: 0.12
Nodes (16): Pet, Allergies, BehaviourNote, ChronicDiseases, Diet, IsNeutered, IsPetvetRegistered, LivingArea (+8 more)

### Community 53 - "Entities/Animals: PoultryFlock"
Cohesion: 0.12
Nodes (14): PoultryFlock, BatchNo, CurrentCount, EnteredOn, EntryAgeDays, HeadCount, House, InitialCount (+6 more)

### Community 54 - "Entities/Field: FieldTask"
Cohesion: 0.12
Nodes (16): FieldTask, Animal, Biosecurity, Description, EstimatedMinutes, Farm, FarmId, FieldPlan (+8 more)

### Community 55 - "Entities/Preventive: PreventiveApplication"
Cohesion: 0.12
Nodes (16): PreventiveApplication, Animal, AnimalId, BulkApplication, BulkApplicationId, Date, Dose, LotNo (+8 more)

### Community 56 - "DataAccess/Configurations: ExtraCatalogData"
Cohesion: 0.16
Nodes (4): ConsentTemplateConfiguration, FeastOfSacrificeDateConfiguration, MessageTemplateConfiguration, ExtraCatalogData

### Community 57 - "Entities/Animals: DateOnly"
Cohesion: 0.24
Nodes (4): Cattle, IsDairy, LactationNo, Use

### Community 58 - "Entities/Laboratory: IncomingResult"
Cohesion: 0.13
Nodes (15): IncomingResult, DeviceProfileName, FileName, LabFile, LabFileId, MatchConfidence, MatchReason, ParsedJson (+7 more)

### Community 59 - "Entities/Laboratory: Sample"
Cohesion: 0.13
Nodes (15): LabPanel, Name, Parameters, SortOrder, Type, Sample, Animal, AnimalId (+7 more)

### Community 60 - "Entities/People: Farm"
Cohesion: 0.13
Nodes (14): Farm, Animals, Customer, CustomerId, District, FarmNo, Latitude, Longitude (+6 more)

### Community 61 - "UI/Common: TurkishLocalizer.cs"
Cohesion: 0.14
Nodes (4): TurkishGridLocalizer, Language, TurkishLocalizer, Language

### Community 62 - "Tests: VetNexus.Entities"
Cohesion: 0.23
Nodes (6): VetNexus.DataAccess.Repositories, VetNexus.Business.Common, VetNexus.Entities, VetNexus.Tests, VetNexus.Tests.Infrastructure, LookupItem

### Community 63 - "Entities/Clinic: Appointment"
Cohesion: 0.14
Nodes (14): Appointment, Animal, AnimalId, CancelReason, Complaint, Customer, CustomerId, EndsAt (+6 more)

### Community 64 - "Entities/Clinic: Examination"
Cohesion: 0.14
Nodes (14): Examination, Animal, AnimalId, Appointment, AppointmentId, Complaint, Date, Diagnosis (+6 more)

### Community 65 - "Entities/Clinic: LabValue"
Cohesion: 0.14
Nodes (14): LabValue, Code, CriticalHigh, CriticalLow, Decimals, Flag, IsCalculated, ParameterName (+6 more)

### Community 66 - "Entities/People: User"
Cohesion: 0.14
Nodes (14): Role, Administrator, Farmer, Secretary, Veterinarian, User, Customer, CustomerId (+6 more)

### Community 67 - "DataAccess/Configurations: PreventiveConfigurations.cs"
Cohesion: 0.21
Nodes (4): BulkApplicationConfiguration, PreventiveApplicationConfiguration, PreventiveProcedureConfiguration, ProductConfiguration

### Community 70 - "Entities/Animals: ExoticAssessment"
Cohesion: 0.15
Nodes (13): ExoticAssessment, Animal, AnimalId, BeakCondition, Date, DentalCondition, FeatherCondition, NailCondition (+5 more)

### Community 71 - "Entities/Clinic: DischargeInstruction"
Cohesion: 0.15
Nodes (13): DischargeInstruction, Animal, AnimalId, ApprovedAt, ApprovedByVeterinarian, ApprovedByVeterinarianId, CheckupDate, Customer (+5 more)

### Community 72 - "Entities/Enums: SampleType"
Cohesion: 0.15
Nodes (13): SampleType, ArterialBlood, Blood, Feces, Milk, NasalSwab, Other, Plasma (+5 more)

### Community 73 - "Entities/Finance: Expense"
Cohesion: 0.15
Nodes (13): ExpenseCategory, Fuel, Medicine, Other, Rent, Staff, Expense, Amount (+5 more)

### Community 74 - "Entities/Preventive: BulkApplication"
Cohesion: 0.15
Nodes (13): BulkApplication, AnimalCount, Date, Farm, FarmId, IsUndone, Procedure, ProcedureId (+5 more)

### Community 75 - "Entities/Stock: StockMovement"
Cohesion: 0.15
Nodes (13): StockMovement, Amount, Date, Description, SourceId, SourceType, StockBatch, StockBatchId (+5 more)

### Community 76 - "Tests/Infrastructure: ServiceTest"
Cohesion: 0.27
Nodes (4): IUnitOfWorkFactory, ServiceTest, Today, SeedTests

### Community 77 - "Entities/Animals: CareCondition"
Cohesion: 0.17
Nodes (12): CareCondition, Animal, AnimalId, CoolZoneCelsius, Date, Diet, EnclosureSize, HasUvbLamp (+4 more)

### Community 78 - "Entities/Enums: StockUnit"
Cohesion: 0.17
Nodes (11): StockType, Consumable, Medicine, Semen, Vaccine, StockUnit, Dose, Gram (+3 more)

### Community 79 - "Entities/Finance: ChequeNote"
Cohesion: 0.17
Nodes (12): ChequeNote, Amount, BankOrDebtor, Customer, CustomerId, DueDate, PaymentEntry, PaymentEntryId (+4 more)

### Community 80 - "DataAccess/Seed: .ExoticProcedures()"
Cohesion: 0.20
Nodes (3): LabCatalogData, P, R

### Community 81 - "UI/Common: Inputs.cs"
Cohesion: 0.20
Nodes (8): DateInput, Date, Required, NumberInput, Integer, OptionalNumberInput, Integer, Number

### Community 82 - "Business/People: VeterinarianForm"
Cohesion: 0.18
Nodes (11): VeterinarianForm, CalendarColor, DiplomaNo, Email, FirstName, Id, LastName, Phone (+3 more)

### Community 83 - "Entities/Animals: Breed"
Cohesion: 0.18
Nodes (11): Breed, CautionNote, IsLocalBreed, Kind, Name, Size, BreedSize, Giant (+3 more)

### Community 84 - "Entities/Animals: MoltRecord"
Cohesion: 0.18
Nodes (10): ExoticSettings, SmallVolumeThresholdMl, UvbChangeIntervalDays, WeightLossThresholdPercent, MoltRecord, Animal, AnimalId, Date (+2 more)

### Community 85 - "Entities/Enums: system_componentmodel"
Cohesion: 0.18
Nodes (8): BiosecurityClass, Clean, Monitored, Suspicious, FieldTaskStatus, Completed, Pending, Postponed

### Community 86 - "Entities/Reproduction: SyncProtocolStep"
Cohesion: 0.18
Nodes (11): SyncProtocolStep, Day, Description, Dose, IsInsemination, Order, Protocol, ProtocolId (+3 more)

### Community 87 - "UI/Common: Choice"
Cohesion: 0.31
Nodes (4): Choice, Value, Choices, Item

### Community 88 - "Business/Common: DateTime"
Cohesion: 0.24
Nodes (7): IClock, Now, Today, SystemClock, Now, DateTimeInput, Value

### Community 89 - "DataAccess/Configurations: FieldConfigurations.cs"
Cohesion: 0.27
Nodes (3): FieldPlanConfiguration, FieldSettingsConfiguration, FieldTaskConfiguration

### Community 90 - "Entities/Clinic: AntibioticSusceptibility"
Cohesion: 0.20
Nodes (9): AntibioticSusceptibility, Antibiotic, Result, TestResult, TestResultId, SusceptibilityResult, Intermediate, Resistant (+1 more)

### Community 91 - "Entities/Enums: AnimalGroup"
Cohesion: 0.20
Nodes (8): AnimalGroup, Cattle, Exotic, Horse, Pet, Poultry, SmallRuminant, AnimalKindExtensions

### Community 92 - "Entities/Enums: AnimalKind"
Cohesion: 0.20
Nodes (9): AnimalKind, Cat, Cattle, Chicken, Dog, Exotic, Goat, Horse (+1 more)

### Community 93 - "Entities/Enums: TestType"
Cohesion: 0.20
Nodes (10): TestType, Antibiogram, Biochemistry, BloodGas, Hemogram, Other, RapidTest, Ultrasound (+2 more)

### Community 94 - "Entities/Enums: ServiceType"
Cohesion: 0.20
Nodes (10): ServiceType, Examination, Hospitalization, Insemination, LabTest, Other, Parasite, Preventive (+2 more)

### Community 95 - "Entities/Laboratory: LabParameter"
Cohesion: 0.20
Nodes (10): LabParameter, Code, Decimals, Name, Panel, PanelId, ReferenceRanges, SortOrder (+2 more)

### Community 96 - "Entities/Laboratory: LabReferenceRange"
Cohesion: 0.20
Nodes (10): LabReferenceRange, AgeGroup, CriticalHigh, CriticalLow, High, Kind, Low, Parameter (+2 more)

### Community 97 - "Business: DatabaseInitializer"
Cohesion: 0.31
Nodes (3): VetNexus.Business, DatabaseInitializer, IDatabaseInitializer

### Community 99 - "DataAccess/Repositories: UnitOfWork"
Cohesion: 0.28
Nodes (4): ConcurrencyException, UnitOfWork, UnitOfWorkFactory, 7. Bağımlılık yönetimi

### Community 100 - "Entities/Clinic: Hospitalization"
Cohesion: 0.22
Nodes (9): Hospitalization, AdmittedAt, Animal, AnimalId, CageNo, DischargedAt, Notes, Veterinarian (+1 more)

### Community 101 - "Entities/Clinic: HospitalizationNote"
Cohesion: 0.22
Nodes (9): HospitalizationNote, Date, GivenMedicines, Hospitalization, HospitalizationId, Note, Temperature, Veterinarian (+1 more)

### Community 102 - "Entities/Enums: FinanceEnums.cs"
Cohesion: 0.22
Nodes (8): ChequeStatus, Bounced, Collected, InPortfolio, EntryType, Debt, Payment, Reversal

### Community 103 - "Entities/Field: FieldPlan"
Cohesion: 0.22
Nodes (8): FieldPlan, Date, SeparateSuspiciousTour, Tasks, TotalKm, TotalMinutes, Veterinarian, VeterinarianId

### Community 105 - "Entities/Clinic: ExaminationPrescription"
Cohesion: 0.25
Nodes (8): ExaminationPrescription, Days, Dose, Examination, ExaminationId, Product, ProductId, Route

### Community 106 - "Entities/Clinic: Inpatient.cs"
Cohesion: 0.25
Nodes (7): ConsentTemplate, RiskText, SurgeryType, Type, ConsentType, Hospitalization, Surgery

### Community 107 - "Entities/Enums: ClinicEnums.cs"
Cohesion: 0.25
Nodes (7): DischargeInstructionStatus, Approved, Draft, SurgeryStatus, Completed, Planned, Started

### Community 108 - "Entities/Enums: SurgeryType"
Cohesion: 0.25
Nodes (8): SurgeryType, Caesarean, DentalScaling, ForeignBody, Neutering, Other, SoftTissue, ToothExtraction

### Community 109 - "Entities/Enums: StockMovementType"
Cohesion: 0.25
Nodes (8): StockMovementType, Application, CountAdjustment, Disposal, Entry, Return, Sale, Waste

### Community 110 - "Entities/Finance: PaymentAllocation"
Cohesion: 0.25
Nodes (7): PaymentAllocation, Amount, DebtEntry, DebtEntryId, PaymentEntry, PaymentEntryId, SourceTypes

### Community 111 - "Entities/Preventive: Product"
Cohesion: 0.25
Nodes (7): Product, ActiveIngredient, ForbiddenInPregnancy, Manufacturer, Name, Type, Unit

### Community 112 - "Entities/Reproduction: InseminationSettings"
Cohesion: 0.25
Nodes (8): InseminationSettings, CheckMaxDay, CheckMinDay, EstrusRecheckDay, NitrogenRefillIntervalDays, NitrogenWarningDays, WindowMaxHours, WindowMinHours

### Community 113 - "Entities/Reproduction: ReproductionParameter"
Cohesion: 0.25
Nodes (8): ReproductionParameter, CheckMaxDays, CheckMinDays, DryOffDays, EstrusCycleDays, GestationDays, Kind, PostpartumWaitDays

### Community 114 - "Tests/Infrastructure: TestDatabase"
Cohesion: 0.29
Nodes (3): DatabaseCollection, TestDatabase, Services

### Community 117 - "Entities/Enums: AdministrationRoute"
Cohesion: 0.29
Nodes (7): AdministrationRoute, DrinkingWater, IM, Intramammary, IV, Oral, SC

### Community 118 - "Entities/Enums: LabFlag"
Cohesion: 0.29
Nodes (7): LabFlag, CriticalHigh, CriticalLow, High, Low, NoReference, Normal

### Community 119 - "Entities/Enums: RuleType"
Cohesion: 0.29
Nodes (7): RuleType, AgeBased, Campaign, EventBased, Manual, Periodic, Seasonal

### Community 120 - "Entities/Enums: ReproductionEventType"
Cohesion: 0.29
Nodes (7): ReproductionEventType, Abortion, Birth, DryOff, Estrus, Insemination, PregnancyCheck

### Community 121 - "Entities/Finance: ServicePrice"
Cohesion: 0.29
Nodes (7): ServicePrice, AnimalGroup, Procedure, ProcedureId, Service, UnitPrice, ValidFrom

### Community 122 - "Entities/Reproduction: Bull"
Cohesion: 0.29
Nodes (7): Bull, BreedName, Kind, Name, Note, ProductionCentre, RegistryNo

### Community 123 - "Entities/Stock: StockWithdrawalPeriod"
Cohesion: 0.29
Nodes (7): StockWithdrawalPeriod, EggDays, Kind, MeatDays, MilkDays, StockItem, StockItemId

### Community 124 - "Entities/Clinic: Examinations.cs"
Cohesion: 0.33
Nodes (5): CriticalAntibiotic, Name, FeastOfSacrificeDate, FirstDay, Year

### Community 125 - "Entities/Enums: ExoticTracking"
Cohesion: 0.33
Nodes (6): ExoticTracking, DentalCheck, FeatherBeakNail, Hibernation, Molting, None

### Community 126 - "Entities/Enums: AppointmentStatus"
Cohesion: 0.33
Nodes (6): AppointmentStatus, Arrived, Cancelled, Completed, NoShow, Planned

### Community 127 - "Entities/Enums: FieldTaskType"
Cohesion: 0.33
Nodes (6): FieldTaskType, Appointment, Collection, Preventive, Reproduction, Surveillance

### Community 128 - "Entities/Enums: PaymentMethod"
Cohesion: 0.33
Nodes (6): PaymentMethod, Card, Cash, Cheque, PromissoryNote, Transfer

### Community 129 - "Entities/Enums: MatchConfidence"
Cohesion: 0.33
Nodes (6): MatchConfidence, Exact, High, Low, Medium, None

### Community 130 - "Entities/Enums: FarmType"
Cohesion: 0.33
Nodes (6): FarmType, Cattle, HorseFarm, Mixed, Poultry, SmallRuminant

### Community 131 - "Entities/Enums: ProcedureType"
Cohesion: 0.33
Nodes (6): ProcedureType, Care, Checkup, Parasite, Screening, Vaccine

### Community 132 - "Entities/Laboratory: LabFile"
Cohesion: 0.33
Nodes (6): LabFile, Content, ContentHash, ContentType, Name, UploadedAt

### Community 136 - "Entities/Enums: PreventiveEnums.cs"
Cohesion: 0.40
Nodes (4): ProductType, Antiparasitic, Medicine, Vaccine

### Community 137 - "desktop: desktop/README.md"
Cohesion: 0.50
Nodes (3): Gerekenler, Testler, Çalıştırma

### Community 139 - "Entities/Enums: Urgency"
Cohesion: 0.50
Nodes (4): Urgency, Emergency, Normal, Today

## Knowledge Gaps
- **1090 isolated node(s):** `Now`, `Today`, `Now`, `EditRecords`, `EditAnimals` (+1085 more)
  These have ≤1 connection - possible missing edges or undocumented components. (Counts symbols only; 1159 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **14 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `BaseEntity` connect `Entities/Common: BaseEntity` to `Entities/Messaging: OutgoingMessage`, `Entities/Laboratory: LabFile`, `Business/People: Guid`, `Entities/Reproduction: ReproductionRecord`, `Entities/Clinic: TestResult`, `Entities/People: Customer`, `Entities/Preventive: PreventiveProcedure`, `Entities/Animals: ExoticAnimal`, `Entities/Animals: RegisteredAnimal`, `Entities/Clinic: Treatment`, `Entities/Laboratory: DeviceProfile`, `Entities/Animals: WeightMeasurement`, `Entities/People: WorkScheduleDialog`, `Entities/Clinic: ConsentForm`, `Entities/People: Veterinarian`, `Entities/Reproduction: SyncProtocolRun`, `Entities/Stock: StockItem`, `Entities/Clinic: Surgery`, `Entities/Field: FieldSettings`, `Entities/Finance: AccountEntry`, `Entities/Reproduction: SyncProtocolTask`, `Entities/Stock: StockBatch`, `Entities/Field: FieldTask`, `Entities/Preventive: PreventiveApplication`, `Entities/Laboratory: IncomingResult`, `Entities/Laboratory: Sample`, `Entities/People: Farm`, `Entities/Clinic: Appointment`, `Entities/Clinic: Examination`, `Entities/Clinic: LabValue`, `Entities/People: User`, `Entities/Animals: ExoticAssessment`, `Entities/Clinic: DischargeInstruction`, `Entities/Finance: Expense`, `Entities/Preventive: BulkApplication`, `Entities/Stock: StockMovement`, `Entities/Animals: CareCondition`, `Entities/Finance: ChequeNote`, `Entities/Animals: Breed`, `Entities/Animals: MoltRecord`, `Entities/Reproduction: SyncProtocolStep`, `Business/Common: DateTime`, `Entities/Clinic: AntibioticSusceptibility`, `Entities/Laboratory: LabParameter`, `Entities/Laboratory: LabReferenceRange`, `Entities/Clinic: Hospitalization`, `Entities/Clinic: HospitalizationNote`, `Entities/Field: FieldPlan`, `Entities/Clinic: ExaminationPrescription`, `Entities/Clinic: Inpatient.cs`, `Entities/Finance: PaymentAllocation`, `Entities/Preventive: Product`, `Entities/Reproduction: InseminationSettings`, `Entities/Reproduction: ReproductionParameter`, `Entities/Finance: ServicePrice`, `Entities/Reproduction: Bull`, `Entities/Stock: StockWithdrawalPeriod`, `Entities/Clinic: Examinations.cs`?**
  _High betweenness centrality (0.164) - this node is a cross-community bridge._
- **What connects `Now`, `Today`, `Now` to the rest of the system?**
  _1090 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `DataAccess/Configurations: EntityTypeBuilder` be split into smaller, more focused modules?**
  _Cohesion score 0.07293868921775898 - nodes in this community are weakly interconnected._
- **Why does `EntityConfiguration` connect `DataAccess/Configurations: EntityConfiguration` to `DataAccess/Configurations: EntityTypeBuilder`, `DataAccess/Configurations: List`, `DataAccess/Configurations: AnimalConfigurations.cs`, `DataAccess/Configurations: PreventiveConfigurations.cs`, `DataAccess/Configurations: .ExoticSpecies()`, `DataAccess/Configurations: MoltRecordConfiguration`, `DataAccess/Configurations: PoultryDeathConfiguration`, `DataAccess/Configurations: OOP kavramları nerede`, `DataAccess/Configurations: ReproductionConfigurations.cs`, `DataAccess/Configurations: StockConfigurations.cs`, `DataAccess/Configurations: ExtraCatalogData`, `DataAccess/Configurations: FieldConfigurations.cs`, `DataAccess/Configurations: VetNexus.DataAccess.Configurations`?**
  _High betweenness centrality (0.076) - this node is a cross-community bridge._
- **Should `DataAccess/Configurations: AnimalConfigurations.cs` be split into smaller, more focused modules?**
  _Cohesion score 0.08013937282229965 - nodes in this community are weakly interconnected._
- **Why does `PreventiveProcedure` connect `Entities/Preventive: PreventiveProcedure` to `Entities/Enums: ProcedureType`, `Business/People: Guid`, `Entities/Animals: ExoticAnimal`, `Entities/Animals: RegisteredAnimal`, `Entities/Enums: AnimalEnums.cs`, `Entities/Common: BaseEntity`, `Entities/Animals: Pet`, `Entities/Animals: PoultryFlock`, `Entities/Preventive: PreventiveApplication`, `Entities/Animals: DateOnly`, `Entities/Preventive: BulkApplication`, `Tests/Infrastructure: ServiceTest`, `Entities/Animals: Breed`, `Entities/Enums: AnimalGroup`, `Entities/Enums: AnimalKind`, `Entities/Preventive: Product`, `Entities/Enums: RuleType`, `Entities/Enums: ReproductionEventType`, `Entities/Finance: ServicePrice`?**
  _High betweenness centrality (0.068) - this node is a cross-community bridge._
- **Should `UI/Common: VeterinariansPage` be split into smaller, more focused modules?**
  _Cohesion score 0.1226890756302521 - nodes in this community are weakly interconnected._