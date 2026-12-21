# Graph Report - desktop + docs  (2026-12-21)

## Corpus Check
- Corpus is ~36,096 words - fits in a single context window. You may not need a graph.

## Summary
- 1970 nodes · 3291 edges · 131 communities (112 shown, 19 thin omitted)
- Extraction: 96% EXTRACTED · 4% INFERRED · 0% AMBIGUOUS · INFERRED: 139 edges (avg confidence: 0.85)
- Token cost: 0 input · 0 output

## Community Hubs (Navigation)
- DataAccess/Configurations: EntityConfiguration
- Entities/Enums: SampleType
- Entities/Enums: system_componentmodel
- Entities/Animals: ExoticAssessment
- Entities/Messaging: OutgoingMessage
- docs: docs/ANALIZ.md
- Entities/Field: FieldTask
- DataAccess/Configurations: 11. Şema sapmaları
- Entities/People: Customer
- Entities/Reproduction: ReproductionRecord
- DataAccess/Configurations: ReproductionConfigurations.cs
- Tests: VetNexus.Tests
- DataAccess/Configurations: LaboratoryConfigurations.cs
- DataAccess/Configurations: VetNexus.DataAccess.Configurations
- Entities/People: Veterinarian
- DataAccess/Configurations: EntityTypeBuilder
- Entities/Clinic: TestResult
- Entities/Preventive: PreventiveProcedure
- DataAccess/Configurations: PeopleConfigurations.cs
- Entities/Animals: ExoticAnimal
- UI/Common: ModulePage
- Business/Common: Permission
- Entities/Animals: RegisteredAnimal
- Entities/Clinic: Treatment
- Entities/Animals: WeightMeasurement
- Entities/Enums: AnimalEnums.cs
- Entities/Animals: Animal
- Entities/Clinic: ConsentForm
- UI/Common: MainForm
- Business/Common: ServiceBase
- Tests/Infrastructure: TestDatabase
- DataAccess/Seed: DemoDataBuilder
- UI/Common: EditDialog
- Entities/Reproduction: SyncProtocolRun
- Entities/Stock: StockItem
- Entities/Clinic: Surgery
- Entities/Enums: ReproductionEnums.cs
- Entities/Field: FieldSettings
- Entities/Finance: AccountEntry
- Entities/Reproduction: SyncProtocolTask
- Entities/Stock: StockBatch
- Entities/Field: VetNexus.Entities
- UI/Common: DataGrid
- UI: .Handle()
- DataAccess/Repositories: IRepository
- Business/Common: Result
- DataAccess/Configurations: StockConfigurations.cs
- DataAccess/Seed: List
- Entities/Animals: Pet
- Entities/Animals: PoultryFlock
- Entities/Preventive: PreventiveApplication
- DataAccess: .AddDataAccess()
- Business/Identity: OOP kavramları nerede
- Tests: ServiceTest
- DataAccess/Repositories: docs/MIMARI.md
- Entities/Laboratory: IncomingResult
- Entities/Common: BaseEntity
- Entities/Animals: DateOnly
- DataAccess: VetNexusDbContext
- Business/Common: Validator
- Business: .AddVetNexus()
- Entities/Clinic: ExaminationPrescription
- Entities/Clinic: Appointment
- Entities/Clinic: Examination
- Entities/Clinic: LabValue
- Entities/Laboratory: DeviceProfile
- Entities/People: Farm
- DataAccess/Configurations: FinanceConfigurations.cs
- Entities/Clinic: DischargeInstruction
- Entities/Finance: Expense
- Entities/Preventive: BulkApplication
- Entities/Stock: StockMovement
- UI/Common: Inputs.cs
- UI/Common: VetNexus.UI.Common
- Entities/Animals: .AddHerds()
- Entities/Enums: LaboratoryEnums.cs
- Entities/Enums: StockUnit
- Entities/Finance: ChequeNote
- UI/Common: Choice
- Entities/Animals: Breed
- Entities/Reproduction: SyncProtocolStep
- UI/Common: LoginForm
- Business/Common: VetNexus.Business.Common
- Business/Common: Formatting
- Entities/Clinic: AntibioticSusceptibility
- Entities/Enums: AnimalGroup
- Entities/Enums: AnimalKind
- Entities/Enums: ServiceType
- Entities/Laboratory: LabParameter
- Entities/Laboratory: LabReferenceRange
- Entities/Laboratory: Sample
- docs: docs/ILERLEME.md
- .: LabCatalogData
- DataAccess/Repositories: IUnitOfWork
- Entities/Clinic: Hospitalization
- Entities/Clinic: HospitalizationNote
- Entities/Enums: FinanceEnums.cs
- Entities/Laboratory: Laboratory.cs
- Entities/People: User
- DataAccess/Seed: VetNexus.DataAccess.Seed
- Entities/Common: Guid
- Entities/Clinic: Inpatient.cs
- Entities/Enums: SurgeryType
- Entities/Enums: StockMovementType
- Entities/Finance: PaymentAllocation
- Entities/Reproduction: InseminationSettings
- Entities/Reproduction: ReproductionParameter
- UI/Common: .Execute()
- Business/Common: DateTime
- Entities/Enums: AdministrationRoute
- Entities/Enums: LabFlag
- Entities/Enums: ReproductionEventType
- Entities/Finance: ServicePrice
- Entities/Preventive: Product
- Entities/Reproduction: Bull
- Entities/Stock: StockWithdrawalPeriod
- UI/Common: OptionalNumberInput
- Entities/Enums: PaymentMethod
- Entities/Enums: MatchConfidence
- Entities/Laboratory: LabFile
- UI/Forms: VetNexus.Business.Identity
- Entities/Enums: PanelType
- Entities/Laboratory: LabPanel
- DataAccess/Configurations: .Procedure()
- DataAccess/Configurations: ProductConfiguration
- Entities/Enums: EstrusDetectionMethod
- DataAccess/Configurations: Breed
- DataAccess/Configurations: ExaminationConfiguration
- DataAccess/Configurations: PaymentAllocationConfiguration
- UI/Common: Item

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
- `9. Web'e özgü kısımlar ve masaüstü karşılıkları` --references--> `CurrentUser`  [EXTRACTED]
  docs/ANALIZ.md → desktop/VetNexus.Business/Common/Session.cs
- `OOP kavramları nerede` --references--> `CurrentUser`  [EXTRACTED]
  docs/FOY_UYUM.md → desktop/VetNexus.Business/Common/Session.cs

## Import Cycles
- None detected.

## Communities (131 total, 19 thin omitted)

### Community 0 - "DataAccess/Configurations: EntityConfiguration"
Cohesion: 0.07
Nodes (15): AntibioticSusceptibilityConfiguration, AppointmentConfiguration, ConsentFormConfiguration, ConsentTemplateConfiguration, CriticalAntibioticConfiguration, DischargeInstructionConfiguration, ExaminationPrescriptionConfiguration, FeastOfSacrificeDateConfiguration (+7 more)

### Community 1 - "Entities/Enums: SampleType"
Cohesion: 0.04
Nodes (44): AppointmentStatus, Arrived, Cancelled, Completed, NoShow, Planned, DischargeInstructionStatus, Approved (+36 more)

### Community 2 - "Entities/Enums: system_componentmodel"
Cohesion: 0.05
Nodes (29): EnumText, FarmType, Cattle, HorseFarm, Mixed, Poultry, SmallRuminant, Role (+21 more)

### Community 3 - "Entities/Animals: ExoticAssessment"
Cohesion: 0.06
Nodes (35): CareCondition, Animal, AnimalId, CoolZoneCelsius, Date, Diet, EnclosureSize, HasUvbLamp (+27 more)

### Community 4 - "Entities/Messaging: OutgoingMessage"
Cohesion: 0.06
Nodes (32): MessageChannel, Sms, WhatsApp, MessageStatus, Failed, NoConsent, Queued, Sent (+24 more)

### Community 5 - "docs: docs/ANALIZ.md"
Cohesion: 0.06
Nodes (32): 1. Uygulamanın amacı, 2. Kullanıcı rolleri ve yetkileri, 3.10 Mesajlaşma, 3.11 Laboratuvar, 3.12 Ortak / sistem, 3.13 Enum listesi, 3.1 Kişiler, 3.2 İşletme (+24 more)

### Community 6 - "Entities/Field: FieldTask"
Cohesion: 0.07
Nodes (30): BiosecurityClass, Clean, Monitored, Suspicious, FieldTaskStatus, Completed, Pending, Postponed (+22 more)

### Community 7 - "DataAccess/Configurations: 11. Şema sapmaları"
Cohesion: 0.11
Nodes (13): AnimalConfiguration, CattleConfiguration, ExoticAnimalConfiguration, HorseConfiguration, PetConfiguration, PoultryFlockConfiguration, RegisteredAnimalConfiguration, Identity (+5 more)

### Community 8 - "Entities/People: Customer"
Cohesion: 0.08
Nodes (25): CompanyCustomer, ContactPerson, DisplayName, IdentityNo, TaxNo, TaxOffice, Title, Customer (+17 more)

### Community 9 - "Entities/Reproduction: ReproductionRecord"
Cohesion: 0.07
Nodes (29): ReproductionRecord, Animal, AnimalId, BirthEase, Bull, BullId, Date, EstrusAt (+21 more)

### Community 10 - "DataAccess/Configurations: ReproductionConfigurations.cs"
Cohesion: 0.10
Nodes (9): BullConfiguration, InseminationSettingsConfiguration, InseminatorConfiguration, ReproductionParameterConfiguration, ReproductionRecordConfiguration, SyncProtocolConfiguration, SyncProtocolRunConfiguration, SyncProtocolStepConfiguration (+1 more)

### Community 11 - "Tests: VetNexus.Tests"
Cohesion: 0.09
Nodes (27): VetNexus.Business, net8.0, Microsoft.NET.Sdk, VetNexus.DataAccess, net8.0, Microsoft.EntityFrameworkCore.Design (8.0.22), Microsoft.NET.Sdk, VetNexus.Entities (+19 more)

### Community 12 - "DataAccess/Configurations: LaboratoryConfigurations.cs"
Cohesion: 0.10
Nodes (9): DeviceColumnMappingConfiguration, DeviceProfileConfiguration, IncomingResultConfiguration, LabFileConfiguration, LabParameterConfiguration, LabReferenceRangeConfiguration, LabSettingsConfiguration, SampleConfiguration (+1 more)

### Community 13 - "DataAccess/Configurations: VetNexus.DataAccess.Configurations"
Cohesion: 0.10
Nodes (8): VetNexus.DataAccess.Configurations, FieldPlanConfiguration, FieldSettingsConfiguration, FieldTaskConfiguration, MessageTemplateConfiguration, OutgoingMessageConfiguration, BulkApplicationConfiguration, PreventiveApplicationConfiguration

### Community 14 - "Entities/People: Veterinarian"
Cohesion: 0.08
Nodes (25): Veterinarian, CalendarColor, DailyWorkMinutes, DiplomaNo, Email, FirstName, FullName, LastName (+17 more)

### Community 15 - "DataAccess/Configurations: EntityTypeBuilder"
Cohesion: 0.12
Nodes (8): CareConditionConfiguration, ExoticAssessmentConfiguration, ExoticSettingsConfiguration, ExoticSpeciesConfiguration, MilkMeasurementConfiguration, MoltRecordConfiguration, PoultryDeathConfiguration, WeightMeasurementConfiguration

### Community 16 - "Entities/Clinic: TestResult"
Cohesion: 0.08
Nodes (26): TestResult, Animal, AnimalId, AttachmentPath, CollectedAt, Date, DeviceName, Examination (+18 more)

### Community 17 - "Entities/Preventive: PreventiveProcedure"
Cohesion: 0.08
Nodes (26): PreventiveProcedure, DairyCondition, DayOffset, DaysBetweenDoses, DefaultProduct, DefaultProductId, DoseNo, EndMonth (+18 more)

### Community 18 - "DataAccess/Configurations: PeopleConfigurations.cs"
Cohesion: 0.11
Nodes (8): CompanyCustomerConfiguration, CustomerConfiguration, FarmConfiguration, PersonCustomerConfiguration, UserConfiguration, VeterinarianConfiguration, VeterinarianLeaveConfiguration, VeterinarianWorkingHourConfiguration

### Community 19 - "Entities/Animals: ExoticAnimal"
Cohesion: 0.09
Nodes (23): ExoticAnimal, CitesDocumentNo, Class, IsBirthDateEstimated, IsFoodAnimal, IsForFood, IsPetvetRegistered, PetvetRegisteredOn (+15 more)

### Community 20 - "UI/Common: ModulePage"
Cohesion: 0.13
Nodes (3): ModulePage, Body, Toolbar

### Community 21 - "Business/Common: Permission"
Cohesion: 0.13
Nodes (15): Permission, DeleteAnimals, EditAnimals, EditCustomers, EditRecords, EditVeterinarians, ExitAnimals, ManageSettings (+7 more)

### Community 22 - "Entities/Animals: RegisteredAnimal"
Cohesion: 0.09
Nodes (19): RegisteredAnimal, Breed, BreedId, ExitedOn, ExitReason, Farm, FarmId, HeadCount (+11 more)

### Community 23 - "Entities/Clinic: Treatment"
Cohesion: 0.09
Nodes (23): Treatment, Animal, AnimalId, Days, Diagnosis, Dose, DoseUnit, EggWithdrawalEnd (+15 more)

### Community 24 - "Entities/Animals: WeightMeasurement"
Cohesion: 0.09
Nodes (21): MilkMeasurement, Animal, AnimalId, Date, Litres, Session, PoultryDeath, Count (+13 more)

### Community 25 - "Entities/Enums: AnimalEnums.cs"
Cohesion: 0.09
Nodes (21): CattleUse, Beef, Combined, Dairy, ExoticTracking, DentalCheck, FeatherBeakNail, Hibernation (+13 more)

### Community 26 - "Entities/Animals: Animal"
Cohesion: 0.10
Nodes (20): Animal, BirthDate, Color, DeathCause, EarTag, ExpectedBirthDate, HasActiveCycle, IsPregnant (+12 more)

### Community 27 - "Entities/Clinic: ConsentForm"
Cohesion: 0.10
Nodes (21): ConsentForm, AnaesthesiaApproved, Animal, AnimalId, Customer, CustomerId, EstimatedFeeMax, EstimatedFeeMin (+13 more)

### Community 28 - "UI/Common: MainForm"
Cohesion: 0.15
Nodes (7): ButtonKind, Danger, Primary, Secondary, MainForm, IsLogout, 9. Web'e özgü kısımlar ve masaüstü karşılıkları

### Community 29 - "Business/Common: ServiceBase"
Cohesion: 0.16
Nodes (7): ServiceBase, CurrentUserId, Now, Today, Units, User, ServiceContext

### Community 30 - "Tests/Infrastructure: TestDatabase"
Cohesion: 0.14
Nodes (5): IUnitOfWorkFactory, DatabaseCollection, TestDatabase, Services, SeedTests

### Community 32 - "UI/Common: EditDialog"
Cohesion: 0.15
Nodes (3): EditDialog, AutoHeight, SuccessMessage

### Community 33 - "Entities/Reproduction: SyncProtocolRun"
Cohesion: 0.11
Nodes (18): Inseminator, CertificateNo, FullName, Phone, SyncProtocol, Description, Name, Steps (+10 more)

### Community 34 - "Entities/Stock: StockItem"
Cohesion: 0.11
Nodes (19): StockItem, ActiveIngredient, AmountPerPackage, AntibioticClass, Batches, Bull, BullId, CriticalLevel (+11 more)

### Community 35 - "Entities/Clinic: Surgery"
Cohesion: 0.11
Nodes (18): Surgery, AnaesthesiaMethod, Animal, AnimalId, AsaClass, Complications, Date, DischargeNote (+10 more)

### Community 36 - "Entities/Enums: ReproductionEnums.cs"
Cohesion: 0.11
Nodes (17): BirthEase, Assisted, Difficult, Easy, InseminationMethod, Artificial, Natural, PregnancyResult (+9 more)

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

### Community 41 - "Entities/Field: VetNexus.Entities"
Cohesion: 0.12
Nodes (11): VetNexus.Entities, ISoftDelete, IsDeleted, FieldPlan, Date, SeparateSuspiciousTour, Tasks, TotalKm (+3 more)

### Community 43 - "UI: .Handle()"
Cohesion: 0.21
Nodes (4): VetNexus.UI, GlobalExceptionHandler, MissingSettingException, Program

### Community 44 - "DataAccess/Repositories: IRepository"
Cohesion: 0.20
Nodes (3): VetNexus.DataAccess.Repositories, IRepository, Repository

### Community 45 - "Business/Common: Result"
Cohesion: 0.18
Nodes (6): Result, Result, Value, FieldErrors, IsSuccess, Message

### Community 46 - "DataAccess/Configurations: StockConfigurations.cs"
Cohesion: 0.17
Nodes (5): NitrogenTankConfiguration, StockBatchConfiguration, StockItemConfiguration, StockMovementConfiguration, StockWithdrawalPeriodConfiguration

### Community 48 - "Entities/Animals: Pet"
Cohesion: 0.12
Nodes (16): Pet, Allergies, BehaviourNote, ChronicDiseases, Diet, IsNeutered, IsPetvetRegistered, LivingArea (+8 more)

### Community 49 - "Entities/Animals: PoultryFlock"
Cohesion: 0.12
Nodes (14): PoultryFlock, BatchNo, CurrentCount, EnteredOn, EntryAgeDays, HeadCount, House, InitialCount (+6 more)

### Community 50 - "Entities/Preventive: PreventiveApplication"
Cohesion: 0.12
Nodes (16): PreventiveApplication, Animal, AnimalId, BulkApplication, BulkApplicationId, Date, Dose, LotNo (+8 more)

### Community 51 - "DataAccess: .AddDataAccess()"
Cohesion: 0.14
Nodes (4): VetNexus.DataAccess, VetNexus.Business, ServiceRegistration, DataAccessRegistration

### Community 52 - "Business/Identity: OOP kavramları nerede"
Cohesion: 0.22
Nodes (6): AuthService, IAuthService, ChangePasswordDialog, Dikkat edilecekler, OOP kavramları nerede, 4. Web → masaüstü eşleme

### Community 53 - "Tests: ServiceTest"
Cohesion: 0.21
Nodes (4): AuthServiceTests, Auth, ServiceTest, Today

### Community 54 - "DataAccess/Repositories: docs/MIMARI.md"
Cohesion: 0.15
Nodes (9): ConcurrencyException, UnitOfWork, UnitOfWorkFactory, 10. Bilinçli farklar, 12. Yapay zeka, 1. Teknolojiler, 7. Bağımlılık yönetimi, 8. Hata yönetimi (+1 more)

### Community 55 - "Entities/Laboratory: IncomingResult"
Cohesion: 0.13
Nodes (15): IncomingResult, DeviceProfileName, FileName, LabFile, LabFileId, MatchConfidence, MatchReason, ParsedJson (+7 more)

### Community 56 - "Entities/Common: BaseEntity"
Cohesion: 0.25
Nodes (10): BaseEntity, CreatedAt, Id, IsDeleted, RowVersion, UpdatedAt, 10. Belirsizlikler, 3. Varlıklar (+2 more)

### Community 57 - "Entities/Animals: DateOnly"
Cohesion: 0.25
Nodes (4): Cattle, IsDairy, LactationNo, Use

### Community 58 - "DataAccess: VetNexusDbContext"
Cohesion: 0.20
Nodes (3): DesignTimeDbContextFactory, DatabaseSeeder, VetNexusDbContext

### Community 61 - "Entities/Clinic: ExaminationPrescription"
Cohesion: 0.14
Nodes (13): CriticalAntibiotic, Name, ExaminationPrescription, Days, Dose, Examination, ExaminationId, Product (+5 more)

### Community 62 - "Entities/Clinic: Appointment"
Cohesion: 0.14
Nodes (14): Appointment, Animal, AnimalId, CancelReason, Complaint, Customer, CustomerId, EndsAt (+6 more)

### Community 63 - "Entities/Clinic: Examination"
Cohesion: 0.14
Nodes (14): Examination, Animal, AnimalId, Appointment, AppointmentId, Complaint, Date, Diagnosis (+6 more)

### Community 64 - "Entities/Clinic: LabValue"
Cohesion: 0.14
Nodes (14): LabValue, Code, CriticalHigh, CriticalLow, Decimals, Flag, IsCalculated, ParameterName (+6 more)

### Community 65 - "Entities/Laboratory: DeviceProfile"
Cohesion: 0.14
Nodes (14): DeviceColumnMapping, Column, ParameterCode, Profile, ProfileId, DeviceProfile, DateColumn, DeviceName (+6 more)

### Community 66 - "Entities/People: Farm"
Cohesion: 0.14
Nodes (14): Farm, Animals, Customer, CustomerId, District, FarmNo, Latitude, Longitude (+6 more)

### Community 67 - "DataAccess/Configurations: FinanceConfigurations.cs"
Cohesion: 0.21
Nodes (4): AccountEntryConfiguration, ChequeNoteConfiguration, ExpenseConfiguration, ServicePriceConfiguration

### Community 68 - "Entities/Clinic: DischargeInstruction"
Cohesion: 0.15
Nodes (13): DischargeInstruction, Animal, AnimalId, ApprovedAt, ApprovedByVeterinarian, ApprovedByVeterinarianId, CheckupDate, Customer (+5 more)

### Community 69 - "Entities/Finance: Expense"
Cohesion: 0.15
Nodes (13): ExpenseCategory, Fuel, Medicine, Other, Rent, Staff, Expense, Amount (+5 more)

### Community 70 - "Entities/Preventive: BulkApplication"
Cohesion: 0.15
Nodes (13): BulkApplication, AnimalCount, Date, Farm, FarmId, IsUndone, Procedure, ProcedureId (+5 more)

### Community 71 - "Entities/Stock: StockMovement"
Cohesion: 0.15
Nodes (13): StockMovement, Amount, Date, Description, SourceId, SourceType, StockBatch, StockBatchId (+5 more)

### Community 72 - "UI/Common: Inputs.cs"
Cohesion: 0.18
Nodes (8): CheckList, CheckedValues, DateInput, Date, Required, DateTimeInput, NumberInput, Integer

### Community 73 - "UI/Common: VetNexus.UI.Common"
Cohesion: 0.18
Nodes (4): VetNexus.UI.Common, MenuEntry, Navigation, 5. Navigasyon

### Community 74 - "Entities/Animals: .AddHerds()"
Cohesion: 0.18
Nodes (8): Horse, Use, SmallRuminant, HorseUse, Breeding, Farming, Racing, Riding

### Community 75 - "Entities/Enums: LaboratoryEnums.cs"
Cohesion: 0.17
Nodes (11): IncomingResultStatus, Approved, Pending, Rejected, LabAgeGroup, Adult, Young, LabSource (+3 more)

### Community 76 - "Entities/Enums: StockUnit"
Cohesion: 0.17
Nodes (11): StockType, Consumable, Medicine, Semen, Vaccine, StockUnit, Dose, Gram (+3 more)

### Community 77 - "Entities/Finance: ChequeNote"
Cohesion: 0.17
Nodes (12): ChequeNote, Amount, BankOrDebtor, Customer, CustomerId, DueDate, PaymentEntry, PaymentEntryId (+4 more)

### Community 78 - "UI/Common: Choice"
Cohesion: 0.29
Nodes (3): Choice, Value, Choices

### Community 79 - "Entities/Animals: Breed"
Cohesion: 0.18
Nodes (11): Breed, CautionNote, IsLocalBreed, Kind, Name, Size, BreedSize, Giant (+3 more)

### Community 80 - "Entities/Reproduction: SyncProtocolStep"
Cohesion: 0.18
Nodes (11): SyncProtocolStep, Day, Description, Dose, IsInsemination, Order, Protocol, ProtocolId (+3 more)

### Community 82 - "Business/Common: VetNexus.Business.Common"
Cohesion: 0.22
Nodes (4): VetNexus.Business.Common, VetNexus.Tests, VetNexus.Tests.Infrastructure, LookupItem

### Community 84 - "Entities/Clinic: AntibioticSusceptibility"
Cohesion: 0.22
Nodes (6): LabPanelConfiguration, AntibioticSusceptibility, Antibiotic, Result, TestResult, TestResultId

### Community 85 - "Entities/Enums: AnimalGroup"
Cohesion: 0.20
Nodes (8): AnimalGroup, Cattle, Exotic, Horse, Pet, Poultry, SmallRuminant, AnimalKindExtensions

### Community 86 - "Entities/Enums: AnimalKind"
Cohesion: 0.20
Nodes (9): AnimalKind, Cat, Cattle, Chicken, Dog, Exotic, Goat, Horse (+1 more)

### Community 87 - "Entities/Enums: ServiceType"
Cohesion: 0.20
Nodes (10): ServiceType, Examination, Hospitalization, Insemination, LabTest, Other, Parasite, Preventive (+2 more)

### Community 88 - "Entities/Laboratory: LabParameter"
Cohesion: 0.20
Nodes (10): LabParameter, Code, Decimals, Name, Panel, PanelId, ReferenceRanges, SortOrder (+2 more)

### Community 89 - "Entities/Laboratory: LabReferenceRange"
Cohesion: 0.20
Nodes (10): LabReferenceRange, AgeGroup, CriticalHigh, CriticalLow, High, Kind, Low, Parameter (+2 more)

### Community 90 - "Entities/Laboratory: Sample"
Cohesion: 0.20
Nodes (10): Sample, Animal, AnimalId, CollectedAt, Panel, PanelId, SampleNo, Type (+2 more)

### Community 91 - "docs: docs/ILERLEME.md"
Cohesion: 0.20
Nodes (9): Adım 1, Adım 2, Adım 3, Adım 4, Adım kayıtları, Bilinen sorunlar / açık konular, Durum, Hazırlık (+1 more)

### Community 92 - ".: LabCatalogData"
Cohesion: 0.25
Nodes (3): LabCatalogData, P, R

### Community 94 - "Entities/Clinic: Hospitalization"
Cohesion: 0.22
Nodes (9): Hospitalization, AdmittedAt, Animal, AnimalId, CageNo, DischargedAt, Notes, Veterinarian (+1 more)

### Community 95 - "Entities/Clinic: HospitalizationNote"
Cohesion: 0.22
Nodes (9): HospitalizationNote, Date, GivenMedicines, Hospitalization, HospitalizationId, Note, Temperature, Veterinarian (+1 more)

### Community 96 - "Entities/Enums: FinanceEnums.cs"
Cohesion: 0.22
Nodes (8): ChequeStatus, Bounced, Collected, InPortfolio, EntryType, Debt, Payment, Reversal

### Community 97 - "Entities/Laboratory: Laboratory.cs"
Cohesion: 0.22
Nodes (8): LabSettings, AnionGapTolerance, BhbThreshold, CalciumLowThreshold, WatchedFolder, DeviceProfile, DeviceProfileId, Path

### Community 98 - "Entities/People: User"
Cohesion: 0.22
Nodes (9): User, Customer, CustomerId, LastLoginAt, PasswordHash, Role, UserName, Veterinarian (+1 more)

### Community 101 - "Entities/Clinic: Inpatient.cs"
Cohesion: 0.25
Nodes (7): ConsentTemplate, RiskText, SurgeryType, Type, ConsentType, Hospitalization, Surgery

### Community 102 - "Entities/Enums: SurgeryType"
Cohesion: 0.25
Nodes (8): SurgeryType, Caesarean, DentalScaling, ForeignBody, Neutering, Other, SoftTissue, ToothExtraction

### Community 103 - "Entities/Enums: StockMovementType"
Cohesion: 0.25
Nodes (8): StockMovementType, Application, CountAdjustment, Disposal, Entry, Return, Sale, Waste

### Community 104 - "Entities/Finance: PaymentAllocation"
Cohesion: 0.25
Nodes (7): PaymentAllocation, Amount, DebtEntry, DebtEntryId, PaymentEntry, PaymentEntryId, SourceTypes

### Community 105 - "Entities/Reproduction: InseminationSettings"
Cohesion: 0.25
Nodes (8): InseminationSettings, CheckMaxDay, CheckMinDay, EstrusRecheckDay, NitrogenRefillIntervalDays, NitrogenWarningDays, WindowMaxHours, WindowMinHours

### Community 106 - "Entities/Reproduction: ReproductionParameter"
Cohesion: 0.25
Nodes (8): ReproductionParameter, CheckMaxDays, CheckMinDays, DryOffDays, EstrusCycleDays, GestationDays, Kind, PostpartumWaitDays

### Community 108 - "Business/Common: DateTime"
Cohesion: 0.38
Nodes (5): IClock, Now, Today, SystemClock, Now

### Community 109 - "Entities/Enums: AdministrationRoute"
Cohesion: 0.29
Nodes (7): AdministrationRoute, DrinkingWater, IM, Intramammary, IV, Oral, SC

### Community 110 - "Entities/Enums: LabFlag"
Cohesion: 0.29
Nodes (7): LabFlag, CriticalHigh, CriticalLow, High, Low, NoReference, Normal

### Community 111 - "Entities/Enums: ReproductionEventType"
Cohesion: 0.29
Nodes (7): ReproductionEventType, Abortion, Birth, DryOff, Estrus, Insemination, PregnancyCheck

### Community 112 - "Entities/Finance: ServicePrice"
Cohesion: 0.29
Nodes (7): ServicePrice, AnimalGroup, Procedure, ProcedureId, Service, UnitPrice, ValidFrom

### Community 113 - "Entities/Preventive: Product"
Cohesion: 0.29
Nodes (7): Product, ActiveIngredient, ForbiddenInPregnancy, Manufacturer, Name, Type, Unit

### Community 114 - "Entities/Reproduction: Bull"
Cohesion: 0.29
Nodes (7): Bull, BreedName, Kind, Name, Note, ProductionCentre, RegistryNo

### Community 115 - "Entities/Stock: StockWithdrawalPeriod"
Cohesion: 0.29
Nodes (7): StockWithdrawalPeriod, EggDays, Kind, MeatDays, MilkDays, StockItem, StockItemId

### Community 116 - "UI/Common: OptionalNumberInput"
Cohesion: 0.33
Nodes (3): OptionalNumberInput, Integer, Number

### Community 117 - "Entities/Enums: PaymentMethod"
Cohesion: 0.33
Nodes (6): PaymentMethod, Card, Cash, Cheque, PromissoryNote, Transfer

### Community 118 - "Entities/Enums: MatchConfidence"
Cohesion: 0.33
Nodes (6): MatchConfidence, Exact, High, Low, Medium, None

### Community 119 - "Entities/Laboratory: LabFile"
Cohesion: 0.33
Nodes (6): LabFile, Content, ContentHash, ContentType, Name, UploadedAt

### Community 122 - "Entities/Enums: PanelType"
Cohesion: 0.40
Nodes (5): PanelType, Biochemistry, BloodGasElectrolyte, Custom, Hemogram

### Community 123 - "Entities/Laboratory: LabPanel"
Cohesion: 0.40
Nodes (5): LabPanel, Name, Parameters, SortOrder, Type

### Community 126 - "Entities/Enums: EstrusDetectionMethod"
Cohesion: 0.50
Nodes (4): EstrusDetectionMethod, Observation, Pedometer, TailPaint

## Knowledge Gaps
- **1067 isolated node(s):** `Now`, `Today`, `Now`, `EditRecords`, `EditAnimals` (+1062 more)
  These have ≤1 connection - possible missing edges or undocumented components. (Counts symbols only; 1128 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **19 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `BaseEntity` connect `Entities/Common: BaseEntity` to `Entities/Animals: ExoticAssessment`, `Entities/Messaging: OutgoingMessage`, `Entities/Field: FieldTask`, `Entities/People: Customer`, `Entities/Reproduction: ReproductionRecord`, `Entities/People: Veterinarian`, `Entities/Clinic: TestResult`, `Entities/Preventive: PreventiveProcedure`, `Entities/Animals: ExoticAnimal`, `Entities/Animals: RegisteredAnimal`, `Entities/Clinic: Treatment`, `Entities/Animals: WeightMeasurement`, `Entities/Clinic: ConsentForm`, `Entities/Reproduction: SyncProtocolRun`, `Entities/Stock: StockItem`, `Entities/Clinic: Surgery`, `Entities/Field: FieldSettings`, `Entities/Finance: AccountEntry`, `Entities/Reproduction: SyncProtocolTask`, `Entities/Stock: StockBatch`, `Entities/Field: VetNexus.Entities`, `Entities/Preventive: PreventiveApplication`, `Entities/Laboratory: IncomingResult`, `Entities/Clinic: ExaminationPrescription`, `Entities/Clinic: Appointment`, `Entities/Clinic: Examination`, `Entities/Clinic: LabValue`, `Entities/Laboratory: DeviceProfile`, `Entities/People: Farm`, `Entities/Clinic: DischargeInstruction`, `Entities/Finance: Expense`, `Entities/Preventive: BulkApplication`, `Entities/Stock: StockMovement`, `Entities/Finance: ChequeNote`, `Entities/Animals: Breed`, `Entities/Reproduction: SyncProtocolStep`, `Entities/Clinic: AntibioticSusceptibility`, `Entities/Laboratory: LabParameter`, `Entities/Laboratory: LabReferenceRange`, `Entities/Laboratory: Sample`, `Entities/Clinic: Hospitalization`, `Entities/Clinic: HospitalizationNote`, `Entities/Laboratory: Laboratory.cs`, `Entities/People: User`, `Entities/Common: Guid`, `Entities/Clinic: Inpatient.cs`, `Entities/Finance: PaymentAllocation`, `Entities/Reproduction: InseminationSettings`, `Entities/Reproduction: ReproductionParameter`, `Business/Common: DateTime`, `Entities/Finance: ServicePrice`, `Entities/Preventive: Product`, `Entities/Reproduction: Bull`, `Entities/Stock: StockWithdrawalPeriod`, `Entities/Laboratory: LabFile`, `Entities/Laboratory: LabPanel`?**
  _High betweenness centrality (0.179) - this node is a cross-community bridge._
- **What connects `Now`, `Today`, `Now` to the rest of the system?**
  _1067 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `DataAccess/Configurations: EntityConfiguration` be split into smaller, more focused modules?**
  _Cohesion score 0.06956521739130435 - nodes in this community are weakly interconnected._
- **Why does `OOP kavramları nerede` connect `Business/Identity: OOP kavramları nerede` to `DataAccess/Configurations: EntityConfiguration`, `DataAccess/Configurations: 11. Şema sapmaları`, `UI: .Handle()`, `DataAccess/Repositories: IRepository`, `UI/Common: Choice`, `DataAccess/Configurations: PeopleConfigurations.cs`, `UI/Common: ModulePage`, `Business/Common: Permission`, `DataAccess/Repositories: docs/MIMARI.md`, `Entities/Common: BaseEntity`, `Business: .AddVetNexus()`, `Business/Common: ServiceBase`?**
  _High betweenness centrality (0.154) - this node is a cross-community bridge._
- **Should `Entities/Enums: SampleType` be split into smaller, more focused modules?**
  _Cohesion score 0.044444444444444446 - nodes in this community are weakly interconnected._
- **Why does `EntityConfiguration` connect `DataAccess/Configurations: EntityConfiguration` to `DataAccess/Configurations: ExaminationConfiguration`, `DataAccess/Configurations: PaymentAllocationConfiguration`, `DataAccess/Configurations: FinanceConfigurations.cs`, `DataAccess/Configurations: 11. Şema sapmaları`, `DataAccess/Configurations: ReproductionConfigurations.cs`, `DataAccess/Configurations: LaboratoryConfigurations.cs`, `DataAccess/Configurations: VetNexus.DataAccess.Configurations`, `DataAccess/Configurations: StockConfigurations.cs`, `DataAccess/Configurations: EntityTypeBuilder`, `DataAccess/Configurations: PeopleConfigurations.cs`, `Entities/Clinic: AntibioticSusceptibility`, `Business/Identity: OOP kavramları nerede`, `DataAccess/Configurations: .Procedure()`, `DataAccess/Configurations: ProductConfiguration`, `DataAccess/Configurations: Breed`?**
  _High betweenness centrality (0.120) - this node is a cross-community bridge._
- **Should `Entities/Enums: system_componentmodel` be split into smaller, more focused modules?**
  _Cohesion score 0.05128205128205128 - nodes in this community are weakly interconnected._