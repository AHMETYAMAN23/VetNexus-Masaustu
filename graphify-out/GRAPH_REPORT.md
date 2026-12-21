# Graph Report - desktop + docs  (2026-12-21)

## Corpus Check
- 154 files · ~63,690 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 3 file(s) not represented in the graph (top: (none) 2, .props 1)

## Summary
- 2811 nodes · 6818 edges · 148 communities (126 shown, 22 thin omitted)
- Extraction: 87% EXTRACTED · 13% INFERRED · 0% AMBIGUOUS · INFERRED: 908 edges (avg confidence: 0.85)
- Token cost: 0 input · 0 output

## Community Hubs (Navigation)
- DataAccess/Seed: DemoDataBuilder
- UI/Common: AnimalsPage
- .: AnimalDialog
- UI/Common: EditDialog
- Tests: .Ok()
- Business/People: FarmForm
- Business/People: CustomerForm
- Business/People: VeterinarianForm
- Business/Animals: AnimalForm
- Entities/Preventive: PreventiveApplication
- DataAccess/Configurations: OOP kavramları nerede
- Entities/Messaging: OutgoingMessage
- DataAccess/Configurations: EntityConfiguration
- docs: docs/ANALIZ.md
- UI: VetNexus.UI
- Business/Finance: AccountEntry
- Entities/Enums: ReproductionEventType
- Entities/Reproduction: ReproductionRecord
- DataAccess/Configurations: ClinicConfigurations.cs
- DataAccess/Configurations: .UsedBy()
- DataAccess/Configurations: ReproductionConfigurations.cs
- Business/Finance: AccountServiceTests
- DataAccess/Configurations: VetNexus.DataAccess.Configurations
- Business/Common: ServiceBase
- Business/Stock: StockService
- Entities/Clinic: TestResult
- Entities/People: Customer
- Entities/People: Veterinarian
- Entities/Preventive: PreventiveProcedure
- DataAccess/Configurations: AnimalConfigurations.cs
- Entities/Animals: DateOnly
- Business/Finance: ServicePriceForm
- Tests: IStockService
- Business/Stock: StockItemRow
- Entities/Animals: ExoticAnimal
- Entities/Clinic: BaseEntity
- Entities/Clinic: ConsentForm
- Entities/Animals: RegisteredAnimal
- Entities/Clinic: Treatment
- Entities/Clinic: Hospitalization
- Entities/Laboratory: DeviceProfile
- Entities/Stock: StockMovement
- Business/Common: Permission
- Business/Finance: CashService
- Tests: IVeterinarianService
- Entities/Clinic: Examination
- Entities/Enums: AnimalEnums.cs
- docs: docs/MIMARI.md
- UI/Common: Inputs.cs
- .: VetNexusDbContext
- Business/Animals: Result
- Business/Animals: AnimalService
- Entities/Animals: Animal
- Entities/Reproduction: Reproduction.cs
- Business/Finance: Guid
- UI/Common: VetNexus.UI.Common
- Business/Animals: .Check()
- Business/Finance: AccountModels.cs
- docs: docs/ILERLEME.md
- Entities/Enums: StockMovementType
- UI/Modules/People: devexpress_xtraeditors
- DataAccess/Repositories: IRepository
- Entities/Enums: LaboratoryEnums.cs
- Entities/Laboratory: IncomingResult
- Entities/Stock: StockItem
- Entities/Clinic: Surgery
- Entities/Enums: ClinicEnums.cs
- Entities/Reproduction: SyncProtocolStep
- Entities/Field: FieldSettings
- Entities/Finance: AccountEntry
- Entities/Reproduction: SyncProtocolTask
- Entities/Stock: StockBatch
- UI: .Main()
- Tests: VetNexus.Entities
- Business/Common: Result
- Business/Stock: StockItemForm
- Tests/Infrastructure: ServiceTest
- Entities/Animals: Pet
- Entities/Animals: PoultryFlock
- Entities/Enums: AnimalKind
- Entities/Field: FieldTask
- Business/Stock: ReceiveForm
- DataAccess/Configurations: EntityTypeBuilder
- DataAccess/Seed: List
- Entities/Laboratory: Sample
- Entities/People: Farm
- UI/Common: TurkishLocalizer.cs
- Business/Animals: GeneratedRegex
- Entities/Animals: MoltRecord
- Entities/Clinic: LabValue
- Entities/Enums: ServicePrice
- Tests: Role
- Entities/Reproduction: SyncProtocolRun
- DataAccess/Configurations: PreventiveApplication
- Business/Common: DateTime
- Entities/Animals: ExoticAssessment
- Entities/Clinic: DischargeInstruction
- Entities/Enums: SampleType
- UI/Forms: MainForm.cs
- UI/Modules/Finance: VetNexus.Business.Finance
- Entities/Animals: CareCondition
- Entities/Finance: ChequeNote
- UI/Common: DataGrid
- Business/Common: Formatting
- Business/Identity: AuthService
- Business/Stock: .Sell()
- Entities/Animals: Breed
- Entities/Enums: system_componentmodel
- Entities/Enums: ProcedureType
- Business/Animals: AnimalRow
- Business/Finance: AccountEntryKind
- Business/Stock: Gs1Barcode
- DataAccess/Repositories: IUnitOfWork
- Entities/Clinic: AntibioticSusceptibility
- Entities/Enums: TestType
- Entities/Enums: ServiceType
- Entities/Laboratory: LabParameter
- Entities/Laboratory: LabReferenceRange
- UI/Modules/Stock: VetNexus.Business.Stock
- Business/Animals: .Required()
- DataAccess/Seed: LabCatalogData
- Entities/Enums: FinanceEnums.cs
- Entities/Field: FieldPlan
- .: EnumText.cs
- Business/Stock: StockBatchRow
- Business/People: CustomerService
- Entities/Enums: SurgeryType
- Entities/Finance: PaymentAllocation
- DataAccess/Configurations: PeopleConfigurations.cs
- Entities/Enums: LabFlag
- Entities/Enums: RuleType
- Entities/Finance: Expense
- Entities/Reproduction: Bull
- Entities/Stock: StockWithdrawalPeriod
- UI/Common: .Info()
- .: WorkScheduleDialog
- Business/Finance: Period
- Entities/Enums: FieldTaskType
- Entities/Enums: ExpenseCategory
- Entities/Enums: PaymentMethod
- Entities/Enums: FarmType
- Business/People: Customer
- Business/Finance: Adım 6: Cari hesap
- Entities/Common: SequentialGuid.cs
- desktop: desktop/README.md

## God Nodes (most connected - your core abstractions)
1. `BaseEntity` - 77 edges
2. `EntityConfiguration` - 74 edges
3. `AnimalForm` - 65 edges
4. `PreventiveProcedure` - 50 edges
5. `ReproductionRecord` - 49 edges
6. `Animal` - 45 edges
7. `DemoDataBuilder` - 43 edges
8. `AnimalsPage` - 43 edges
9. `TestResult` - 42 edges
10. `VetNexus.Entities` - 41 edges

## Surprising Connections (you probably didn't know these)
- `11. Şema sapmaları` --references--> `Kind`  [EXTRACTED]
  docs/MIMARI.md → desktop/VetNexus.Entities/Animals/AnimalRecords.cs
- `8. Hata yönetimi` --references--> `GlobalExceptionHandler`  [EXTRACTED]
  docs/MIMARI.md → desktop/VetNexus.UI/Common/GlobalExceptionHandler.cs
- `4. Web → masaüstü eşleme` --references--> `AnimalService`  [EXTRACTED]
  docs/MIMARI.md → desktop/VetNexus.Business/Animals/AnimalService.cs
- `Adım 5` --references--> `Permissions`  [EXTRACTED]
  docs/ILERLEME.md → desktop/VetNexus.Business/Common/Permission.cs
- `OOP kavramları nerede` --references--> `CurrentUser`  [EXTRACTED]
  docs/FOY_UYUM.md → desktop/VetNexus.Business/Common/Session.cs

## Import Cycles
- None detected.

## Communities (148 total, 22 thin omitted)

### Community 0 - "DataAccess/Seed: DemoDataBuilder"
Cohesion: 0.05
Nodes (26): VetNexus.DataAccess.Seed, VetNexus.Business, DatabaseInitializer, IDatabaseInitializer, ServiceRegistration, DatabaseSeeder, DemoDataBuilder, SeedPasswords (+18 more)

### Community 1 - "UI/Common: AnimalsPage"
Cohesion: 0.12
Nodes (15): ModulePage, Body, Toolbar, AnimalsPage, AccountEntriesPage, AccountsPage, CashPage, ChequesPage (+7 more)

### Community 2 - ".: AnimalDialog"
Cohesion: 0.12
Nodes (25): Choices, ChangePasswordDialog, AnimalDialog, Kind, AnimalExitDialog, AnimalSeriesDialog, FlockDeathDialog, WeightDialog (+17 more)

### Community 3 - "UI/Common: EditDialog"
Cohesion: 0.06
Nodes (12): EditDialog, FullWidth, SuccessMessage, StatCards, Theme, LoginForm, MainForm, IsLogout (+4 more)

### Community 4 - "Tests: .Ok()"
Cohesion: 0.13
Nodes (15): AnimalExitForm, IAnimalExitService, AnimalFilter, CustomerId, FarmId, IncludeInactive, Kind, Search (+7 more)

### Community 5 - "Business/People: FarmForm"
Cohesion: 0.08
Nodes (23): District, DistrictCatalog, FarmForm, CustomerId, District, FarmNo, Id, Latitude (+15 more)

### Community 6 - "Business/People: CustomerForm"
Cohesion: 0.09
Nodes (25): CustomerForm, Address, AllowsSms, AllowsWhatsApp, ContactPerson, DefaultDueDays, Email, FirstName (+17 more)

### Community 7 - "Business/People: VeterinarianForm"
Cohesion: 0.08
Nodes (20): LeaveRow, VeterinarianForm, CalendarColor, DiplomaNo, Email, FirstName, Id, LastName (+12 more)

### Community 8 - "Business/Animals: AnimalForm"
Cohesion: 0.05
Nodes (36): AnimalForm, Allergies, BatchNo, BehaviourNote, BirthDate, BreedId, CattleUse, CitesDocumentNo (+28 more)

### Community 9 - "Entities/Preventive: PreventiveApplication"
Cohesion: 0.06
Nodes (36): BulkApplication, AnimalCount, Date, Farm, FarmId, IsUndone, Procedure, ProcedureId (+28 more)

### Community 10 - "DataAccess/Configurations: OOP kavramları nerede"
Cohesion: 0.09
Nodes (16): AnimalConfiguration, CattleConfiguration, ExoticAnimalConfiguration, HorseConfiguration, PetConfiguration, PoultryFlockConfiguration, RegisteredAnimalConfiguration, CompanyCustomerConfiguration (+8 more)

### Community 11 - "Entities/Messaging: OutgoingMessage"
Cohesion: 0.06
Nodes (32): MessageChannel, Sms, WhatsApp, MessageStatus, Failed, NoConsent, Queued, Sent (+24 more)

### Community 12 - "DataAccess/Configurations: EntityConfiguration"
Cohesion: 0.09
Nodes (11): EntityConfiguration, DeviceColumnMappingConfiguration, DeviceProfileConfiguration, IncomingResultConfiguration, LabFileConfiguration, LabPanelConfiguration, LabParameterConfiguration, LabReferenceRangeConfiguration (+3 more)

### Community 13 - "docs: docs/ANALIZ.md"
Cohesion: 0.06
Nodes (32): 1. Uygulamanın amacı, 2. Kullanıcı rolleri ve yetkileri, 3.10 Mesajlaşma, 3.11 Laboratuvar, 3.12 Ortak / sistem, 3.13 Enum listesi, 3.1 Kişiler, 3.2 İşletme (+24 more)

### Community 14 - "UI: VetNexus.UI"
Cohesion: 0.08
Nodes (30): VetNexus.Business, net8.0, Microsoft.NET.Sdk, VetNexus.DataAccess, net8.0, Microsoft.EntityFrameworkCore.Design (8.0.22), Microsoft.NET.Sdk, VetNexus.Entities (+22 more)

### Community 16 - "Entities/Enums: ReproductionEventType"
Cohesion: 0.07
Nodes (28): BirthEase, Assisted, Difficult, Easy, EstrusDetectionMethod, Observation, Pedometer, TailPaint (+20 more)

### Community 17 - "Entities/Reproduction: ReproductionRecord"
Cohesion: 0.07
Nodes (29): ReproductionRecord, Animal, AnimalId, BirthEase, Bull, BullId, Date, EstrusAt (+21 more)

### Community 18 - "DataAccess/Configurations: ClinicConfigurations.cs"
Cohesion: 0.10
Nodes (9): AntibioticSusceptibilityConfiguration, ConsentFormConfiguration, ConsentTemplateConfiguration, CriticalAntibioticConfiguration, DischargeInstructionConfiguration, ExaminationPrescriptionConfiguration, FeastOfSacrificeDateConfiguration, HospitalizationNoteConfiguration (+1 more)

### Community 19 - "DataAccess/Configurations: .UsedBy()"
Cohesion: 0.10
Nodes (9): AnimalExitService, MilkMeasurementConfiguration, AppointmentConfiguration, ExaminationConfiguration, HospitalizationConfiguration, SurgeryConfiguration, TestResultConfiguration, TreatmentConfiguration (+1 more)

### Community 20 - "DataAccess/Configurations: ReproductionConfigurations.cs"
Cohesion: 0.10
Nodes (9): BullConfiguration, InseminationSettingsConfiguration, InseminatorConfiguration, ReproductionParameterConfiguration, ReproductionRecordConfiguration, SyncProtocolConfiguration, SyncProtocolRunConfiguration, SyncProtocolStepConfiguration (+1 more)

### Community 21 - "Business/Finance: AccountServiceTests"
Cohesion: 0.18
Nodes (9): DebtForm, EntryFilter, PaymentForm, IAccountService, AccountServiceTests, Accounts, Cash, Cheques (+1 more)

### Community 23 - "DataAccess/Configurations: VetNexus.DataAccess.Configurations"
Cohesion: 0.10
Nodes (8): VetNexus.DataAccess.Configurations, FieldPlanConfiguration, FieldSettingsConfiguration, AccountEntryConfiguration, ExpenseConfiguration, PaymentAllocationConfiguration, MessageTemplateConfiguration, OutgoingMessageConfiguration

### Community 24 - "Business/Common: ServiceBase"
Cohesion: 0.10
Nodes (10): ServiceBase, CurrentUserId, Now, Today, Units, User, ServiceContext, ConcurrencyException (+2 more)

### Community 25 - "Business/Stock: StockService"
Cohesion: 0.19
Nodes (3): StockLedger, WithdrawalForm, StockService

### Community 26 - "Entities/Clinic: TestResult"
Cohesion: 0.08
Nodes (26): TestResult, Animal, AnimalId, AttachmentPath, CollectedAt, Date, DeviceName, Examination (+18 more)

### Community 27 - "Entities/People: Customer"
Cohesion: 0.08
Nodes (25): CompanyCustomer, ContactPerson, DisplayName, IdentityNo, TaxNo, TaxOffice, Title, Customer (+17 more)

### Community 28 - "Entities/People: Veterinarian"
Cohesion: 0.08
Nodes (25): Veterinarian, CalendarColor, DailyWorkMinutes, DiplomaNo, Email, FirstName, FullName, LastName (+17 more)

### Community 29 - "Entities/Preventive: PreventiveProcedure"
Cohesion: 0.08
Nodes (26): PreventiveProcedure, DairyCondition, DayOffset, DaysBetweenDoses, DefaultProduct, DefaultProductId, DoseNo, EndMonth (+18 more)

### Community 30 - "DataAccess/Configurations: AnimalConfigurations.cs"
Cohesion: 0.11
Nodes (8): BreedConfiguration, CareConditionConfiguration, ExoticAssessmentConfiguration, ExoticSettingsConfiguration, ExoticSpeciesConfiguration, MoltRecordConfiguration, PoultryDeathConfiguration, WeightMeasurementConfiguration

### Community 31 - "Entities/Animals: DateOnly"
Cohesion: 0.13
Nodes (12): Cattle, IsDairy, LactationNo, Use, Horse, Use, SmallRuminant, HorseUse (+4 more)

### Community 32 - "Business/Finance: ServicePriceForm"
Cohesion: 0.14
Nodes (11): IServicePriceService, ServicePriceForm, AnimalGroup, Id, RowVersion, Service, UnitPrice, ServicePriceRow (+3 more)

### Community 33 - "Tests: IStockService"
Cohesion: 0.22
Nodes (3): IStockService, StockServiceTests, Service

### Community 35 - "Business/Stock: StockItemRow"
Cohesion: 0.12
Nodes (14): MovementFilter, ReceivableItem, StockItemRow, AvailableText, CriticalText, ExpiredText, TypeText, StockMovementRow (+6 more)

### Community 36 - "Entities/Animals: ExoticAnimal"
Cohesion: 0.09
Nodes (23): ExoticAnimal, CitesDocumentNo, Class, IsBirthDateEstimated, IsFoodAnimal, IsForFood, IsPetvetRegistered, PetvetRegisteredOn (+15 more)

### Community 37 - "Entities/Clinic: BaseEntity"
Cohesion: 0.09
Nodes (22): Appointment, Animal, AnimalId, CancelReason, Complaint, Customer, CustomerId, EndsAt (+14 more)

### Community 38 - "Entities/Clinic: ConsentForm"
Cohesion: 0.08
Nodes (24): ConsentForm, AnaesthesiaApproved, Animal, AnimalId, Customer, CustomerId, EstimatedFeeMax, EstimatedFeeMin (+16 more)

### Community 39 - "Entities/Animals: RegisteredAnimal"
Cohesion: 0.09
Nodes (19): RegisteredAnimal, Breed, BreedId, ExitedOn, ExitReason, Farm, FarmId, HeadCount (+11 more)

### Community 40 - "Entities/Clinic: Treatment"
Cohesion: 0.09
Nodes (23): Treatment, Animal, AnimalId, Days, Diagnosis, Dose, DoseUnit, EggWithdrawalEnd (+15 more)

### Community 41 - "Entities/Clinic: Hospitalization"
Cohesion: 0.09
Nodes (22): ConsentTemplate, RiskText, SurgeryType, Type, Hospitalization, AdmittedAt, Animal, AnimalId (+14 more)

### Community 42 - "Entities/Laboratory: DeviceProfile"
Cohesion: 0.09
Nodes (22): DeviceColumnMapping, Column, ParameterCode, Profile, ProfileId, DeviceProfile, DateColumn, DeviceName (+14 more)

### Community 43 - "Entities/Stock: StockMovement"
Cohesion: 0.09
Nodes (22): User, Customer, CustomerId, LastLoginAt, PasswordHash, Role, UserName, Veterinarian (+14 more)

### Community 44 - "Business/Common: Permission"
Cohesion: 0.12
Nodes (16): Permission, DeleteAnimals, EditAnimals, EditCustomers, EditRecords, EditVeterinarians, ExitAnimals, ManageSettings (+8 more)

### Community 45 - "Business/Finance: CashService"
Cohesion: 0.21
Nodes (8): CashReport, Closing, CashService, ExpenseForm, ExpenseRow, ICashService, PaymentMethodTotal, VeterinarianRevenue

### Community 46 - "Tests: IVeterinarianService"
Cohesion: 0.23
Nodes (3): IVeterinarianService, VeterinarianServiceTests, Service

### Community 47 - "Entities/Clinic: Examination"
Cohesion: 0.09
Nodes (22): Examination, Animal, AnimalId, Appointment, AppointmentId, Complaint, Date, Diagnosis (+14 more)

### Community 48 - "Entities/Enums: AnimalEnums.cs"
Cohesion: 0.09
Nodes (21): CattleUse, Beef, Combined, Dairy, ExoticTracking, DentalCheck, FeatherBeakNail, Hibernation (+13 more)

### Community 49 - "docs: docs/MIMARI.md"
Cohesion: 0.13
Nodes (14): CreatedAt, Id, IsDeleted, RowVersion, UpdatedAt, 10. Belirsizlikler, 3. Varlıklar, 5. Veritabanı şeması (tablo tablo) (+6 more)

### Community 50 - "UI/Common: Inputs.cs"
Cohesion: 0.10
Nodes (15): CheckList, CheckedValues, Choice, Value, DateInput, Date, Required, DateTimeInput (+7 more)

### Community 51 - ".: VetNexusDbContext"
Cohesion: 0.11
Nodes (5): VetNexus.DataAccess, DesignTimeDbContextFactory, UnitOfWorkFactory, VetNexusDbContext, 7. Bağımlılık yönetimi

### Community 52 - "Business/Animals: Result"
Cohesion: 0.21
Nodes (5): AnimalSeriesForm, AnimalSeriesService, IAnimalSeriesService, SeriesRow, Status

### Community 54 - "Entities/Animals: Animal"
Cohesion: 0.10
Nodes (20): Animal, BirthDate, Color, DeathCause, EarTag, ExpectedBirthDate, HasActiveCycle, IsPregnant (+12 more)

### Community 55 - "Entities/Reproduction: Reproduction.cs"
Cohesion: 0.10
Nodes (20): InseminationSettings, CheckMaxDay, CheckMinDay, EstrusRecheckDay, NitrogenRefillIntervalDays, NitrogenWarningDays, WindowMaxHours, WindowMinHours (+12 more)

### Community 56 - "Business/Finance: Guid"
Cohesion: 0.19
Nodes (6): ChequeRow, Receipt, Remaining, ChequeService, IChequeService, ChequeNoteConfiguration

### Community 57 - "UI/Common: VetNexus.UI.Common"
Cohesion: 0.11
Nodes (5): VetNexus.UI.Common, ButtonKind, Danger, Primary, Secondary

### Community 58 - "Business/Animals: .Check()"
Cohesion: 0.17
Nodes (4): AnimalMeasurementService, IAnimalMeasurementService, Validator, IsValid

### Community 59 - "Business/Finance: AccountModels.cs"
Cohesion: 0.14
Nodes (18): AccountListFilter, All, Overdue, WithBalance, AccountSummary, MonthNet, AgingBucket, CustomerAccount (+10 more)

### Community 60 - "docs: docs/ILERLEME.md"
Cohesion: 0.12
Nodes (15): IVaccineExportService, VaccineExportRow, VaccineExportService, Adım 1, Adım 2, Adım 3, Adım 4, Adım 6: Depo (+7 more)

### Community 61 - "Entities/Enums: StockMovementType"
Cohesion: 0.10
Nodes (19): StockMovementType, Application, CountAdjustment, Disposal, Entry, Return, Sale, Waste (+11 more)

### Community 62 - "UI/Modules/People: devexpress_xtraeditors"
Cohesion: 0.26
Nodes (4): VetNexus.UI.Modules.People, VetNexus.UI.Modules.Animals, VetNexus.Business.Animals, VetNexus.Business.People

### Community 64 - "Entities/Enums: LaboratoryEnums.cs"
Cohesion: 0.11
Nodes (18): LabAgeGroup, Adult, Young, LabSource, ExternalLab, InHouseDevice, ManualEntry, MatchConfidence (+10 more)

### Community 65 - "Entities/Laboratory: IncomingResult"
Cohesion: 0.11
Nodes (19): IncomingResultStatus, Approved, Pending, Rejected, IncomingResult, DeviceProfileName, FileName, LabFile (+11 more)

### Community 66 - "Entities/Stock: StockItem"
Cohesion: 0.11
Nodes (19): StockItem, ActiveIngredient, AmountPerPackage, AntibioticClass, Batches, Bull, BullId, CriticalLevel (+11 more)

### Community 67 - "Entities/Clinic: Surgery"
Cohesion: 0.11
Nodes (18): Surgery, AnaesthesiaMethod, Animal, AnimalId, AsaClass, Complications, Date, DischargeNote (+10 more)

### Community 68 - "Entities/Enums: ClinicEnums.cs"
Cohesion: 0.11
Nodes (17): AppointmentStatus, Arrived, Cancelled, Completed, NoShow, Planned, DischargeInstructionStatus, Approved (+9 more)

### Community 69 - "Entities/Reproduction: SyncProtocolStep"
Cohesion: 0.11
Nodes (18): AdministrationRoute, DrinkingWater, IM, Intramammary, IV, Oral, SC, SyncProtocolStep (+10 more)

### Community 70 - "Entities/Field: FieldSettings"
Cohesion: 0.11
Nodes (18): FieldSettings, AverageSpeedKmh, BiosecurityExtraMinutes, CareMinutes, CheckupMinutes, ClinicLatitude, ClinicLongitude, CollectionMinutes (+10 more)

### Community 71 - "Entities/Finance: AccountEntry"
Cohesion: 0.11
Nodes (18): AccountEntry, Amount, CollectedByUser, CollectedByUserId, Customer, CustomerId, Date, Description (+10 more)

### Community 72 - "Entities/Reproduction: SyncProtocolTask"
Cohesion: 0.11
Nodes (18): SyncProtocolTask, CompletedOn, Date, Day, Description, Dose, IsCompleted, IsInsemination (+10 more)

### Community 73 - "Entities/Stock: StockBatch"
Cohesion: 0.12
Nodes (17): NitrogenTank, CanisterCount, LastFilledOn, Location, Name, StockBatch, Amount, Canister (+9 more)

### Community 74 - "UI: .Main()"
Cohesion: 0.19
Nodes (4): VetNexus.UI, GlobalExceptionHandler, MissingSettingException, Program

### Community 75 - "Tests: VetNexus.Entities"
Cohesion: 0.27
Nodes (6): VetNexus.DataAccess.Repositories, VetNexus.Business.Common, VetNexus.Entities, VetNexus.Tests, VetNexus.Tests.Infrastructure, LookupItem

### Community 76 - "Business/Common: Result"
Cohesion: 0.19
Nodes (6): Result, Result, Value, FieldErrors, IsSuccess, Message

### Community 77 - "Business/Stock: StockItemForm"
Cohesion: 0.12
Nodes (16): StockItemForm, ActiveIngredient, AmountPerPackage, AntibioticClass, CriticalLevel, ForbiddenInLactation, Id, IsAntibiotic (+8 more)

### Community 78 - "Tests/Infrastructure: ServiceTest"
Cohesion: 0.20
Nodes (6): IUnitOfWorkFactory, ServiceTest, Today, TestDatabase, Services, SeedTests

### Community 79 - "Entities/Animals: Pet"
Cohesion: 0.12
Nodes (16): Pet, Allergies, BehaviourNote, ChronicDiseases, Diet, IsNeutered, IsPetvetRegistered, LivingArea (+8 more)

### Community 80 - "Entities/Animals: PoultryFlock"
Cohesion: 0.12
Nodes (14): PoultryFlock, BatchNo, CurrentCount, EnteredOn, EntryAgeDays, HeadCount, House, InitialCount (+6 more)

### Community 81 - "Entities/Enums: AnimalKind"
Cohesion: 0.15
Nodes (10): AnimalKind, Cat, Cattle, Chicken, Dog, Exotic, Goat, Horse (+2 more)

### Community 82 - "Entities/Field: FieldTask"
Cohesion: 0.12
Nodes (16): FieldTask, Animal, Biosecurity, Description, EstimatedMinutes, Farm, FarmId, FieldPlan (+8 more)

### Community 83 - "Business/Stock: ReceiveForm"
Cohesion: 0.13
Nodes (12): BarcodeMatch, ReceiveForm, Amount, Canister, ExpiresOn, Gtin, LotNo, NitrogenTankId (+4 more)

### Community 84 - "DataAccess/Configurations: EntityTypeBuilder"
Cohesion: 0.20
Nodes (5): NitrogenTankConfiguration, StockBatchConfiguration, StockItemConfiguration, StockMovementConfiguration, StockWithdrawalPeriodConfiguration

### Community 86 - "Entities/Laboratory: Sample"
Cohesion: 0.13
Nodes (15): LabPanel, Name, Parameters, SortOrder, Type, Sample, Animal, AnimalId (+7 more)

### Community 87 - "Entities/People: Farm"
Cohesion: 0.13
Nodes (14): Farm, Animals, Customer, CustomerId, District, FarmNo, Latitude, Longitude (+6 more)

### Community 88 - "UI/Common: TurkishLocalizer.cs"
Cohesion: 0.14
Nodes (4): TurkishGridLocalizer, Language, TurkishLocalizer, Language

### Community 90 - "Entities/Animals: MoltRecord"
Cohesion: 0.14
Nodes (13): ExoticSettings, SmallVolumeThresholdMl, UvbChangeIntervalDays, WeightLossThresholdPercent, MoltRecord, Animal, AnimalId, Date (+5 more)

### Community 91 - "Entities/Clinic: LabValue"
Cohesion: 0.14
Nodes (14): LabValue, Code, CriticalHigh, CriticalLow, Decimals, Flag, IsCalculated, ParameterName (+6 more)

### Community 92 - "Entities/Enums: ServicePrice"
Cohesion: 0.14
Nodes (14): AnimalGroup, Cattle, Exotic, Horse, Pet, Poultry, SmallRuminant, ServicePrice (+6 more)

### Community 93 - "Tests: Role"
Cohesion: 0.20
Nodes (7): Role, Administrator, Farmer, Secretary, Veterinarian, AuthServiceTests, Auth

### Community 94 - "Entities/Reproduction: SyncProtocolRun"
Cohesion: 0.14
Nodes (14): SyncProtocol, Description, Name, Steps, SyncProtocolRun, Animal, AnimalId, Protocol (+6 more)

### Community 95 - "DataAccess/Configurations: PreventiveApplication"
Cohesion: 0.21
Nodes (4): BulkApplicationConfiguration, PreventiveApplicationConfiguration, PreventiveProcedureConfiguration, ProductConfiguration

### Community 96 - "Business/Common: DateTime"
Cohesion: 0.18
Nodes (11): IClock, Now, Today, SystemClock, Now, LabFile, Content, ContentHash (+3 more)

### Community 97 - "Entities/Animals: ExoticAssessment"
Cohesion: 0.15
Nodes (13): ExoticAssessment, Animal, AnimalId, BeakCondition, Date, DentalCondition, FeatherCondition, NailCondition (+5 more)

### Community 98 - "Entities/Clinic: DischargeInstruction"
Cohesion: 0.15
Nodes (13): DischargeInstruction, Animal, AnimalId, ApprovedAt, ApprovedByVeterinarian, ApprovedByVeterinarianId, CheckupDate, Customer (+5 more)

### Community 99 - "Entities/Enums: SampleType"
Cohesion: 0.15
Nodes (13): SampleType, ArterialBlood, Blood, Feces, Milk, NasalSwab, Other, Plasma (+5 more)

### Community 100 - "UI/Forms: MainForm.cs"
Cohesion: 0.20
Nodes (4): VetNexus.UI.Forms, VetNexus.Business.Identity, DataAccessRegistration, DatabaseCollection

### Community 101 - "UI/Modules/Finance: VetNexus.Business.Finance"
Cohesion: 0.24
Nodes (5): VetNexus.Business.Finance, VetNexus.UI.Modules.Finance, MenuGroup, Navigation, EntryGrid

### Community 102 - "Entities/Animals: CareCondition"
Cohesion: 0.17
Nodes (12): CareCondition, Animal, AnimalId, CoolZoneCelsius, Date, Diet, EnclosureSize, HasUvbLamp (+4 more)

### Community 103 - "Entities/Finance: ChequeNote"
Cohesion: 0.17
Nodes (12): ChequeNote, Amount, BankOrDebtor, Customer, CustomerId, DueDate, PaymentEntry, PaymentEntryId (+4 more)

### Community 104 - "UI/Common: DataGrid"
Cohesion: 0.24
Nodes (3): DataGrid, RowColor, RowCount

### Community 107 - "Business/Stock: .Sell()"
Cohesion: 0.33
Nodes (5): IStockSaleService, SaleForm, SellableItem, Text, StockSaleService

### Community 108 - "Entities/Animals: Breed"
Cohesion: 0.18
Nodes (11): Breed, CautionNote, IsLocalBreed, Kind, Name, Size, BreedSize, Giant (+3 more)

### Community 109 - "Entities/Enums: system_componentmodel"
Cohesion: 0.18
Nodes (8): BiosecurityClass, Clean, Monitored, Suspicious, FieldTaskStatus, Completed, Pending, Postponed

### Community 110 - "Entities/Enums: ProcedureType"
Cohesion: 0.18
Nodes (10): ProcedureType, Care, Checkup, Parasite, Screening, Vaccine, ProductType, Antiparasitic (+2 more)

### Community 111 - "Business/Animals: AnimalRow"
Cohesion: 0.22
Nodes (7): AnimalDetails, AnimalEvent, AnimalRow, Age, Reproduction, Status, Warning

### Community 112 - "Business/Finance: AccountEntryKind"
Cohesion: 0.20
Nodes (10): AccountEntryKind, Cancellation, Examination, Hospitalization, Other, Payment, Preventive, ProductSale (+2 more)

### Community 115 - "Entities/Clinic: AntibioticSusceptibility"
Cohesion: 0.20
Nodes (9): AntibioticSusceptibility, Antibiotic, Result, TestResult, TestResultId, SusceptibilityResult, Intermediate, Resistant (+1 more)

### Community 116 - "Entities/Enums: TestType"
Cohesion: 0.20
Nodes (10): TestType, Antibiogram, Biochemistry, BloodGas, Hemogram, Other, RapidTest, Ultrasound (+2 more)

### Community 117 - "Entities/Enums: ServiceType"
Cohesion: 0.20
Nodes (10): ServiceType, Examination, Hospitalization, Insemination, LabTest, Other, Parasite, Preventive (+2 more)

### Community 118 - "Entities/Laboratory: LabParameter"
Cohesion: 0.20
Nodes (10): LabParameter, Code, Decimals, Name, Panel, PanelId, ReferenceRanges, SortOrder (+2 more)

### Community 119 - "Entities/Laboratory: LabReferenceRange"
Cohesion: 0.20
Nodes (10): LabReferenceRange, AgeGroup, CriticalHigh, CriticalLow, High, Kind, Low, Parameter (+2 more)

### Community 122 - "DataAccess/Seed: LabCatalogData"
Cohesion: 0.22
Nodes (3): LabCatalogData, P, R

### Community 123 - "Entities/Enums: FinanceEnums.cs"
Cohesion: 0.22
Nodes (8): ChequeStatus, Bounced, Collected, InPortfolio, EntryType, Debt, Payment, Reversal

### Community 124 - "Entities/Field: FieldPlan"
Cohesion: 0.22
Nodes (8): FieldPlan, Date, SeparateSuspiciousTour, Tasks, TotalKm, TotalMinutes, Veterinarian, VeterinarianId

### Community 126 - "Business/Stock: StockBatchRow"
Cohesion: 0.32
Nodes (6): DetailLine, StockBatchRow, AmountText, IsExpired, Remaining, StockItemDetails

### Community 128 - "Entities/Enums: SurgeryType"
Cohesion: 0.25
Nodes (8): SurgeryType, Caesarean, DentalScaling, ForeignBody, Neutering, Other, SoftTissue, ToothExtraction

### Community 129 - "Entities/Finance: PaymentAllocation"
Cohesion: 0.25
Nodes (7): PaymentAllocation, Amount, DebtEntry, DebtEntryId, PaymentEntry, PaymentEntryId, SourceTypes

### Community 132 - "Entities/Enums: LabFlag"
Cohesion: 0.29
Nodes (7): LabFlag, CriticalHigh, CriticalLow, High, Low, NoReference, Normal

### Community 133 - "Entities/Enums: RuleType"
Cohesion: 0.29
Nodes (7): RuleType, AgeBased, Campaign, EventBased, Manual, Periodic, Seasonal

### Community 134 - "Entities/Finance: Expense"
Cohesion: 0.29
Nodes (7): Expense, Amount, Category, Date, Description, DocumentNo, PaymentMethod

### Community 135 - "Entities/Reproduction: Bull"
Cohesion: 0.29
Nodes (7): Bull, BreedName, Kind, Name, Note, ProductionCentre, RegistryNo

### Community 136 - "Entities/Stock: StockWithdrawalPeriod"
Cohesion: 0.29
Nodes (7): StockWithdrawalPeriod, EggDays, Kind, MeatDays, MilkDays, StockItem, StockItemId

### Community 139 - "Business/Finance: Period"
Cohesion: 0.33
Nodes (5): Period, Custom, ThisMonth, ThisWeek, Today

### Community 140 - "Entities/Enums: FieldTaskType"
Cohesion: 0.33
Nodes (6): FieldTaskType, Appointment, Collection, Preventive, Reproduction, Surveillance

### Community 141 - "Entities/Enums: ExpenseCategory"
Cohesion: 0.33
Nodes (6): ExpenseCategory, Fuel, Medicine, Other, Rent, Staff

### Community 142 - "Entities/Enums: PaymentMethod"
Cohesion: 0.33
Nodes (6): PaymentMethod, Card, Cash, Cheque, PromissoryNote, Transfer

### Community 143 - "Entities/Enums: FarmType"
Cohesion: 0.33
Nodes (6): FarmType, Cattle, HorseFarm, Mixed, Poultry, SmallRuminant

### Community 147 - "desktop: desktop/README.md"
Cohesion: 0.50
Nodes (3): Gerekenler, Testler, Çalıştırma

## Knowledge Gaps
- **1252 isolated node(s):** `Search`, `Kind`, `FarmId`, `CustomerId`, `IncludeInactive` (+1247 more)
  These have ≤1 connection - possible missing edges or undocumented components. (Counts symbols only; 1322 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **22 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `BaseEntity` connect `Entities/Clinic: BaseEntity` to `DataAccess/Seed: DemoDataBuilder`, `Entities/Finance: PaymentAllocation`, `Entities/Finance: Expense`, `Entities/Reproduction: Bull`, `Entities/Stock: StockWithdrawalPeriod`, `Entities/Preventive: PreventiveApplication`, `Entities/Messaging: OutgoingMessage`, `Entities/Reproduction: ReproductionRecord`, `Entities/Clinic: TestResult`, `Entities/People: Customer`, `Entities/People: Veterinarian`, `Entities/Preventive: PreventiveProcedure`, `Entities/Animals: ExoticAnimal`, `Entities/Clinic: ConsentForm`, `Entities/Animals: RegisteredAnimal`, `Entities/Clinic: Treatment`, `Entities/Clinic: Hospitalization`, `Entities/Laboratory: DeviceProfile`, `Entities/Stock: StockMovement`, `Entities/Clinic: Examination`, `docs: docs/MIMARI.md`, `Entities/Reproduction: Reproduction.cs`, `Business/Finance: Guid`, `Entities/Laboratory: IncomingResult`, `Entities/Stock: StockItem`, `Entities/Clinic: Surgery`, `Entities/Reproduction: SyncProtocolStep`, `Entities/Field: FieldSettings`, `Entities/Finance: AccountEntry`, `Entities/Reproduction: SyncProtocolTask`, `Entities/Stock: StockBatch`, `Entities/Field: FieldTask`, `Entities/Laboratory: Sample`, `Entities/People: Farm`, `Entities/Animals: MoltRecord`, `Entities/Clinic: LabValue`, `Entities/Enums: ServicePrice`, `Entities/Reproduction: SyncProtocolRun`, `Business/Common: DateTime`, `Entities/Animals: ExoticAssessment`, `Entities/Clinic: DischargeInstruction`, `Entities/Animals: CareCondition`, `Entities/Finance: ChequeNote`, `Entities/Animals: Breed`, `Entities/Clinic: AntibioticSusceptibility`, `Entities/Laboratory: LabParameter`, `Entities/Laboratory: LabReferenceRange`, `Entities/Field: FieldPlan`?**
  _High betweenness centrality (0.096) - this node is a cross-community bridge._
- **What connects `Search`, `Kind`, `FarmId` to the rest of the system?**
  _1252 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `DataAccess/Seed: DemoDataBuilder` be split into smaller, more focused modules?**
  _Cohesion score 0.05352112676056338 - nodes in this community are weakly interconnected._
- **Why does `EntityConfiguration` connect `DataAccess/Configurations: EntityConfiguration` to `Business/Finance: ServicePriceForm`, `DataAccess/Configurations: PeopleConfigurations.cs`, `Business/People: FarmForm`, `Business/People: VeterinarianForm`, `DataAccess/Configurations: OOP kavramları nerede`, `Business/People: Customer`, `DataAccess/Configurations: ClinicConfigurations.cs`, `DataAccess/Configurations: .UsedBy()`, `DataAccess/Configurations: ReproductionConfigurations.cs`, `DataAccess/Configurations: EntityTypeBuilder`, `DataAccess/Configurations: VetNexus.DataAccess.Configurations`, `Business/Finance: Guid`, `DataAccess/Configurations: AnimalConfigurations.cs`, `DataAccess/Configurations: PreventiveApplication`?**
  _High betweenness centrality (0.062) - this node is a cross-community bridge._
- **Should `UI/Common: AnimalsPage` be split into smaller, more focused modules?**
  _Cohesion score 0.12442396313364056 - nodes in this community are weakly interconnected._
- **Why does `OOP kavramları nerede` connect `DataAccess/Configurations: OOP kavramları nerede` to `UI/Common: AnimalsPage`, `.: AnimalDialog`, `UI/Common: EditDialog`, `Business/Identity: AuthService`, `UI: .Main()`, `Business/Common: Permission`, `DataAccess/Configurations: EntityConfiguration`, `Business/People: Customer`, `docs: docs/MIMARI.md`, `Business/Animals: Result`, `Business/Animals: AnimalService`, `Business/Common: ServiceBase`, `Business/Finance: Guid`?**
  _High betweenness centrality (0.049) - this node is a cross-community bridge._
- **Should `.: AnimalDialog` be split into smaller, more focused modules?**
  _Cohesion score 0.12220205686630368 - nodes in this community are weakly interconnected._