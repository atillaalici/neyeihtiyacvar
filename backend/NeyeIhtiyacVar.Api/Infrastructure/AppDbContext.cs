using Microsoft.EntityFrameworkCore;
using NeyeIhtiyacVar.Api.Domain;

namespace NeyeIhtiyacVar.Api.Infrastructure;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options)
    : DbContext(options)
{
    public DbSet<NeedRequest> NeedRequests => Set<NeedRequest>();

    public DbSet<Category> Categories => Set<Category>();

    public DbSet<CategoryService> CategoryServices => Set<CategoryService>();
    public DbSet<CategoryLibraryWork> CategoryLibraryWorks => Set<CategoryLibraryWork>();
    public DbSet<CategoryLibraryPhrase> CategoryLibraryPhrases => Set<CategoryLibraryPhrase>();
    public DbSet<UnmatchedNeedSearch> UnmatchedNeedSearches => Set<UnmatchedNeedSearch>();

    public DbSet<City> Cities => Set<City>();

    public DbSet<District> Districts => Set<District>();

    public DbSet<ProviderEmergencyDeclaration> ProviderEmergencyDeclarations => Set<ProviderEmergencyDeclaration>();

    public DbSet<ProviderCategoryLibraryWork> ProviderCategoryLibraryWorks
        => Set<ProviderCategoryLibraryWork>();

    public DbSet<Provider> Providers => Set<Provider>();

    public DbSet<ProviderMembership> ProviderMemberships => Set<ProviderMembership>();
    public DbSet<ProviderMembershipPeriod> ProviderMembershipPeriods => Set<ProviderMembershipPeriod>();

    public DbSet<MembershipOrder> MembershipOrders => Set<MembershipOrder>();

    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<InvoiceSettings> InvoiceSettings => Set<InvoiceSettings>();

    public DbSet<BankAccountSettings> BankAccountSettings => Set<BankAccountSettings>();

    public DbSet<AnalyticsEvent> AnalyticsEvents => Set<AnalyticsEvent>();

    public DbSet<MembershipPlan> MembershipPlans => Set<MembershipPlan>();

    public DbSet<PromotionCode> PromotionCodes => Set<PromotionCode>();

    public DbSet<PromotionOrganization> PromotionOrganizations => Set<PromotionOrganization>();

    public DbSet<PromotionCampaign> PromotionCampaigns => Set<PromotionCampaign>();

    public DbSet<PromotionUsage> PromotionUsages => Set<PromotionUsage>();

    public DbSet<ProviderApplication> ProviderApplications => Set<ProviderApplication>();

    public DbSet<BillingInformation> BillingInformations => Set<BillingInformation>();

    public DbSet<LegalAcceptance> LegalAcceptances => Set<LegalAcceptance>();

    public DbSet<AppUser> Users => Set<AppUser>();

    public DbSet<MagicLoginToken> MagicLoginTokens
        => Set<MagicLoginToken>();

    public DbSet<UserExternalLogin> UserExternalLogins => Set<UserExternalLogin>();

    public DbSet<AdminAuditLog> AdminAuditLogs => Set<AdminAuditLog>();

    public DbSet<ProviderOffer> ProviderOffers => Set<ProviderOffer>();

    public DbSet<NeedJob> NeedJobs => Set<NeedJob>();

    public DbSet<ProviderReview> ProviderReviews => Set<ProviderReview>();

    public DbSet<ProviderInteraction> ProviderInteractions => Set<ProviderInteraction>();

    public DbSet<Conversation> Conversations => Set<Conversation>();

    public DbSet<Message> Messages => Set<Message>();

    public DbSet<NeedConversation> NeedConversations => Set<NeedConversation>();

    public DbSet<NeedMessage> NeedMessages => Set<NeedMessage>();

    public DbSet<Notification> Notifications => Set<Notification>();

    public DbSet<EmailOutbox> EmailOutbox => Set<EmailOutbox>();

    public DbSet<AdminApplicationEmailOutbox> AdminApplicationEmailOutbox
        => Set<AdminApplicationEmailOutbox>();

    public DbSet<AdminPushSubscription> AdminPushSubscriptions
        => Set<AdminPushSubscription>();

    public DbSet<AdminApplicationPushOutbox> AdminApplicationPushOutbox
        => Set<AdminApplicationPushOutbox>();



    public DbSet<AccountVerificationCode> AccountVerificationCodes => Set<AccountVerificationCode>();

    public DbSet<ContactRequest> ContactRequests => Set<ContactRequest>();
    public DbSet<ContactReply> ContactReplies => Set<ContactReply>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {

        modelBuilder.Entity<MagicLoginToken>(entity =>
        {
            entity.HasKey(x => x.Id);

            entity.HasIndex(x => x.TokenHash).IsUnique();

            entity.HasIndex(x => x.ExpiresAtUtc);

            entity.HasIndex(x => new
            {
                x.SourceOutboxType,
                x.SourceOutboxId
            });

            entity.Property(x => x.SourceOutboxType)
                .HasMaxLength(50);

            entity.HasIndex(x => new
            {
                x.UserId,
                x.Purpose,
                x.CreatedAtUtc
            });

            entity.Property(x => x.TokenHash)
                .HasMaxLength(64)
                .IsRequired();

            entity.Property(x => x.RecipientEmail)
                .HasMaxLength(254)
                .IsRequired();

            entity.Property(x => x.Purpose)
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(x => x.DestinationPath)
                .HasMaxLength(250)
                .IsRequired();

            entity.HasOne(x => x.User)
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<AdminPushSubscription>(entity =>
        {
            entity.HasKey(x => x.Id);

            entity.HasIndex(x => x.Endpoint).IsUnique();

            entity.HasIndex(x => x.UserId);

            entity.Property(x => x.Endpoint)
                .HasMaxLength(2048)
                .IsRequired();

            entity.Property(x => x.P256dh)
                .HasMaxLength(512)
                .IsRequired();

            entity.Property(x => x.Auth)
                .HasMaxLength(512)
                .IsRequired();

            entity.HasOne(x => x.User)
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<AdminApplicationPushOutbox>(entity =>
        {
            entity.HasKey(x => x.Id);

            entity.Property(x => x.EventType)
                .HasMaxLength(50)
                .HasDefaultValue("provider_application")
                .IsRequired();

            entity.HasIndex(x => new
            {
                x.MembershipOrderId,
                x.PushSubscriptionId,
                x.EventType
            }).IsUnique();

            entity.ToTable(t => t.HasCheckConstraint(
                "CK_AdminApplicationPushOutbox_EventReference",
                """
                ("EventType" = 'provider_application'
                 AND "ProviderApplicationId" IS NOT NULL
                 AND "MembershipOrderId" IS NULL)
                OR
                ("EventType" = 'payment_reported'
                 AND "ProviderApplicationId" IS NULL
                 AND "MembershipOrderId" IS NOT NULL)
                """));

            entity.HasIndex(x => new
            {
                x.ProviderApplicationId,
                x.PushSubscriptionId
            }).IsUnique();

            entity.HasIndex(x => new
            {
                x.Status,
                x.NextAttemptAtUtc
            });

            entity.HasIndex(x => x.RecipientUserId);

            entity.Property(x => x.Title)
                .HasMaxLength(300).IsRequired();

            entity.Property(x => x.Message)
                .HasMaxLength(4000).IsRequired();

            entity.Property(x => x.ActionUrl)
                .HasMaxLength(500).IsRequired();

            entity.Property(x => x.Status)
                .HasMaxLength(20).IsRequired();

            entity.Property(x => x.LastError)
                .HasMaxLength(1000);
        });

        modelBuilder.Entity<AdminApplicationEmailOutbox>(entity =>
        {
            entity.HasKey(x => x.Id);

            entity.HasIndex(x => new
            {
                x.ProviderApplicationId,
                x.RecipientUserId
            }).IsUnique();

            entity.HasIndex(x => new
            {
                x.Status,
                x.NextAttemptAtUtc
            });

            entity.Property(x => x.ToEmail).HasMaxLength(320).IsRequired();
            entity.Property(x => x.RecipientName).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Subject).HasMaxLength(300).IsRequired();
            entity.Property(x => x.Heading).HasMaxLength(300).IsRequired();
            entity.Property(x => x.Message).HasMaxLength(4000).IsRequired();
            entity.Property(x => x.Status).HasMaxLength(20).IsRequired();
            entity.Property(x => x.LastError).HasMaxLength(1000);
        });

        modelBuilder.Entity<EmailOutbox>(entity =>
        {
            entity.HasKey(x => x.Id);

            entity.Property(x => x.EventType)
                .HasMaxLength(50)
                .HasDefaultValue("job_opportunity")
                .IsRequired();

            entity.HasIndex(x => new { x.NeedRequestId, x.RecipientUserId })
                .IsUnique();

            entity.HasIndex(x => new { x.MembershipOrderId, x.RecipientUserId, x.EventType })
                .IsUnique();

            entity.HasIndex(x => new { x.ProviderId, x.EventType })
                .IsUnique();

            entity.HasIndex(x => new
            {
                x.ProviderMembershipId,
                x.MembershipExpiresAtSnapshot,
                x.EventType
            }).IsUnique();

            entity.HasIndex(x => new { x.Status, x.NextAttemptAtUtc });

            entity.ToTable(t => t.HasCheckConstraint(
                "CK_EmailOutbox_EventReference",
                """
                ("EventType" = 'job_opportunity' AND "NeedRequestId" IS NOT NULL AND "MembershipOrderId" IS NULL AND "ProviderId" IS NULL AND "ProviderMembershipId" IS NULL AND "MembershipExpiresAtSnapshot" IS NULL)
                OR
                ("EventType" IN ('payment_reported', 'membership_order_expired') AND "MembershipOrderId" IS NOT NULL AND "NeedRequestId" IS NULL AND "ProviderId" IS NULL AND "ProviderMembershipId" IS NULL AND "MembershipExpiresAtSnapshot" IS NULL)
                OR
                ("EventType" = 'provider_welcome' AND "ProviderId" IS NOT NULL AND "NeedRequestId" IS NULL AND "MembershipOrderId" IS NULL AND "ProviderMembershipId" IS NULL AND "MembershipExpiresAtSnapshot" IS NULL)
                OR
                ("EventType" IN ('membership_reminder_15', 'membership_reminder_7', 'membership_reminder_1') AND "ProviderMembershipId" IS NOT NULL AND "MembershipExpiresAtSnapshot" IS NOT NULL AND "NeedRequestId" IS NULL AND "MembershipOrderId" IS NULL AND "ProviderId" IS NULL)
                """));

            entity.Property(x => x.ToEmail).HasMaxLength(320).IsRequired();
            entity.Property(x => x.RecipientName).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Subject).HasMaxLength(300).IsRequired();
            entity.Property(x => x.Heading).HasMaxLength(300).IsRequired();
            entity.Property(x => x.Message).HasMaxLength(4000).IsRequired();
            entity.Property(x => x.Status).HasMaxLength(20).IsRequired();
            entity.Property(x => x.LastError).HasMaxLength(1000);
        });



        // Talep ve işletme arasında, tekliften bağımsız özel mesajlaşma.
        modelBuilder.Entity<NeedConversation>(entity =>
        {
            entity.HasKey(x => x.Id);

            entity.HasOne(x => x.NeedRequest)
                .WithMany()
                .HasForeignKey(x => x.NeedRequestId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Provider)
                .WithMany()
                .HasForeignKey(x => x.ProviderId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.ProviderOffer)
                .WithMany()
                .HasForeignKey(x => x.ProviderOfferId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => new { x.NeedRequestId, x.ProviderId })
                .IsUnique();
        });

        modelBuilder.Entity<NeedMessage>(entity =>
        {
            entity.HasKey(x => x.Id);

            entity.Property(x => x.Body)
                .HasMaxLength(4000)
                .IsRequired();

            entity.HasOne(x => x.NeedConversation)
                .WithMany(x => x.Messages)
                .HasForeignKey(x => x.NeedConversationId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.SenderUser)
                .WithMany()
                .HasForeignKey(x => x.SenderUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });


        modelBuilder.Entity<ProviderEmergencyDeclaration>(entity =>
        {
            entity.HasKey(x => x.ProviderId);
            entity.HasOne<Provider>().WithMany().HasForeignKey(x => x.ProviderId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<AppUser>().WithMany().HasForeignKey(x => x.DeclaredByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });
        // NIV-MEMBERSHIP-ORDERS
        modelBuilder.Entity<MembershipOrder>(entity =>
        {
            entity.HasKey(x => x.Id);

            entity.Property(x => x.OrderType).HasMaxLength(30).IsRequired();
            entity.Property(x => x.Status).HasMaxLength(30).IsRequired();
            entity.Property(x => x.Currency).HasMaxLength(3).IsRequired();
            entity.Property(x => x.PromotionCode).HasMaxLength(100);
            entity.Property(x => x.PaymentProvider).HasMaxLength(50).IsRequired();
            entity.Property(x => x.PaymentStatus)
                .HasMaxLength(30)
                .HasDefaultValue("not_started")
                .IsRequired();
            entity.Property(x => x.PaymentReference).HasMaxLength(200);
            entity.Property(x => x.PaymentReviewNote).HasMaxLength(500);
            entity.Property(x => x.PlanCodeSnapshot).HasMaxLength(50);
            entity.Property(x => x.PlanNameSnapshot).HasMaxLength(100);

            entity.Property(x => x.OriginalAmount).HasPrecision(12, 2);
            entity.Property(x => x.DiscountAmount).HasPrecision(12, 2);
            entity.Property(x => x.FinalAmount).HasPrecision(12, 2);

            entity.Property(x => x.ListAnnualPriceSnapshot).HasPrecision(12, 2);
            entity.Property(x => x.EffectiveAnnualPriceSnapshot).HasPrecision(12, 2);
            entity.Property(x => x.CampaignNameSnapshot).HasMaxLength(150);
            entity.Property(x => x.CampaignDiscountPercentSnapshot).HasPrecision(5, 2);
            entity.Property(x => x.CampaignDiscountAmountSnapshot).HasPrecision(12, 2);

            entity.Property(x => x.TargetAnnualPriceSnapshot).HasPrecision(12, 2);
            entity.Property(x => x.UpgradeCreditAmount).HasPrecision(12, 2);

            entity.Property(x => x.UpgradeFuturePreviousPrice).HasPrecision(12, 2);
            entity.Property(x => x.UpgradeFuturePayableAmount).HasPrecision(12, 2);
            entity.Property(x => x.UpgradeCurrentPayableAmount).HasPrecision(12, 2);


            entity.HasIndex(x => x.UpgradeMembershipId);
            entity.HasIndex(x => x.RenewalMembershipId);

            entity.HasIndex(x => x.PromotionCode)
                .IsUnique()
                .HasDatabaseName("IX_MembershipOrders_OnePendingPerPromotion")
                .HasFilter("\"Status\" = 'pending' AND \"PromotionCode\" IS NOT NULL");



            entity.HasIndex(x => x.UserId)
                .IsUnique()
                .HasDatabaseName("IX_MembershipOrders_OnePendingPerUser")
                .HasFilter("\"Status\" = 'pending'");

            entity.HasIndex(x => new { x.UserId, x.CreatedAtUtc });
            entity.HasIndex(x => new { x.Status, x.CreatedAtUtc });

            entity.HasIndex(x => new { x.PaymentProvider, x.PaymentReference })
                .IsUnique()
                .HasFilter("\"PaymentReference\" IS NOT NULL");

            entity.HasOne(x => x.User)
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Provider)
                .WithMany()
                .HasForeignKey(x => x.ProviderId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(x => x.Plan)
                .WithMany()
                .HasForeignKey(x => x.PlanId)
                .OnDelete(DeleteBehavior.Restrict);
        });
        // NIV-MEMBERSHIP-ORDERS-END

        // NIV-CONTACT
        modelBuilder.Entity<ContactRequest>(entity =>
        {
            entity.HasKey(x => x.Id);

            entity.Property(x => x.FullName)
                .HasMaxLength(150)
                .IsRequired();

            entity.Property(x => x.Email)
                .HasMaxLength(254)
                .IsRequired();

            entity.Property(x => x.PhoneNumber)
                .HasMaxLength(30);

            entity.Property(x => x.Subject)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(x => x.Message)
                .HasMaxLength(4000)
                .IsRequired();

            entity.Property(x => x.Status)
                .HasMaxLength(30)
                .HasDefaultValue("new")
                .IsRequired();

            entity.HasIndex(x => x.CreatedAtUtc);
            entity.HasIndex(x => x.Status);

            entity.HasOne(x => x.User)
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.SetNull);
        });
        // NIV-CONTACT-END

        // NIV-EXTERNAL-LOGIN
        modelBuilder.Entity<ContactReply>(entity =>
        {
            entity.Property(x => x.Message)
                .HasMaxLength(4000)
                .IsRequired();

            entity.Property(x => x.EmailProviderMessageId)
                .HasMaxLength(200);

            entity.HasIndex(x => x.ContactRequestId);

            entity.HasIndex(x => x.CreatedAtUtc);

            entity.HasOne(x => x.ContactRequest)
                .WithMany(x => x.Replies)
                .HasForeignKey(x => x.ContactRequestId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.AdminUser)
                .WithMany()
                .HasForeignKey(x => x.AdminUserId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<UserExternalLogin>(entity =>
        {
            entity.HasKey(x => x.Id);

            entity.Property(x => x.Provider)
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(x => x.ProviderUserId)
                .HasMaxLength(255)
                .IsRequired();

            entity.Property(x => x.ProviderEmail)
                .HasMaxLength(254);

            entity.HasIndex(x => new { x.Provider, x.ProviderUserId })
                .IsUnique();

            entity.HasIndex(x => new { x.UserId, x.Provider })
                .IsUnique();

            entity.HasOne(x => x.User)
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });
        // NIV-EXTERNAL-LOGIN-END

        // NIV-MESSAGING
        modelBuilder.Entity<Conversation>(entity =>
        {
            entity.HasKey(x => x.Id);

            entity.HasOne(x => x.User)
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Provider)
                .WithMany()
                .HasForeignKey(x => x.ProviderId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Message>(entity =>
        {
            entity.HasKey(x => x.Id);

            entity.Property(x => x.Body)
                .HasMaxLength(4000)
                .IsRequired();

            entity.HasOne(x => x.Conversation)
                .WithMany(x => x.Messages)
                .HasForeignKey(x => x.ConversationId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.SenderUser)
                .WithMany()
                .HasForeignKey(x => x.SenderUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });
        // NIV-MESSAGING-END

        // NIV-V71-CATEGORY-LIBRARY
        modelBuilder.Entity<CategoryLibraryWork>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Name).HasMaxLength(200).IsRequired();
            entity.Property(x => x.NormalizedName).HasMaxLength(200).IsRequired();
            entity.Property(x => x.IsActive).HasDefaultValue(true);
            entity.HasIndex(x => new { x.CategoryServiceId, x.NormalizedName }).IsUnique();
            entity.HasOne(x => x.CategoryService).WithMany().HasForeignKey(x => x.CategoryServiceId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<ProviderCategoryLibraryWork>(entity =>
        {
            entity.HasKey(x => new { x.ProviderId, x.CategoryLibraryWorkId });
            entity.Property(x => x.SlotIndex).HasDefaultValue(0);

            entity.HasIndex(x => x.CategoryLibraryWorkId);

            entity.HasOne(x => x.Provider)
                .WithMany()
                .HasForeignKey(x => x.ProviderId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.CategoryLibraryWork)
                .WithMany()
                .HasForeignKey(x => x.CategoryLibraryWorkId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<CategoryLibraryPhrase>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Phrase).HasMaxLength(500).IsRequired();
            entity.Property(x => x.NormalizedPhrase).HasMaxLength(500).IsRequired();
            entity.Property(x => x.IsActive).HasDefaultValue(true);
            entity.HasIndex(x => x.NormalizedPhrase);
            entity.HasIndex(x => new { x.CategoryLibraryWorkId, x.NormalizedPhrase }).IsUnique();
            entity.HasOne(x => x.Work).WithMany(x => x.Phrases).HasForeignKey(x => x.CategoryLibraryWorkId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<UnmatchedNeedSearch>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Query).HasMaxLength(500).IsRequired();
            entity.Property(x => x.NormalizedQuery).HasMaxLength(500).IsRequired();
            entity.Property(x => x.Status).HasMaxLength(30).HasDefaultValue("pending");
            entity.HasIndex(x => x.NormalizedQuery).IsUnique();
            entity.HasIndex(x => new { x.Status, x.LastSearchedAtUtc });
        });
        // NIV-V71-CATEGORY-LIBRARY-END
        modelBuilder.Entity<Category>(entity =>
        {
            entity.HasIndex(x => x.Slug).IsUnique();

            entity.Property(x => x.Slug)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(x => x.Name)
                .HasMaxLength(150)
                .IsRequired();
        });

        modelBuilder.Entity<CategoryService>(entity =>
        {
            entity.Property(x => x.Name)
                .HasMaxLength(150)
                .IsRequired();

            entity.HasOne(x => x.Category)
                .WithMany(x => x.Services)
                .HasForeignKey(x => x.CategoryId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<City>(entity =>
        {
            entity.HasIndex(x => x.Slug).IsUnique();

            entity.Property(x => x.Slug)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(x => x.Name)
                .HasMaxLength(150)
                .IsRequired();
        });

        modelBuilder.Entity<District>(entity =>
        {
            entity.Property(x => x.Slug)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(x => x.Name)
                .HasMaxLength(150)
                .IsRequired();

            entity.HasIndex(x => new
            {
                x.CityId,
                x.Slug
            }).IsUnique();

            entity.HasOne(x => x.City)
                .WithMany(x => x.Districts)
                .HasForeignKey(x => x.CityId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Provider>(entity =>
        {
            entity.Property(x => x.LastModerationViolationReason)
                .HasMaxLength(1000);

            entity.HasIndex(x => x.Slug).IsUnique();
            entity.HasIndex(x => x.SourceApplicationId).IsUnique();
            entity.HasIndex(x => x.OwnerUserId).IsUnique();
            entity.HasIndex(x => x.PublicationStatus);

            entity.HasIndex(x => new
            {
                x.CitySlug,
                x.DistrictSlug
            });

            entity.HasIndex(x => new
            {
                x.CategorySlug,
                x.ServiceSlug
            });

            entity.Property(x => x.Slug)
                .HasMaxLength(180)
                .IsRequired();

            entity.Property(x => x.BusinessName)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(x => x.ShortDescription)
                .HasMaxLength(300)
                .IsRequired();

            entity.Property(x => x.Description)
                .HasMaxLength(4000);

            entity.Property(x => x.CategorySlug)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(x => x.ServiceSlug)
                .HasMaxLength(150)
                .IsRequired();

            entity.Property(x => x.AdditionalCategorySlug)
                .HasMaxLength(100);

            entity.Property(x => x.CitySlug)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(x => x.DistrictSlug)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(x => x.PublicPhone)
                .HasMaxLength(30);

            entity.Property(x => x.PublicWhatsapp)
                .HasMaxLength(30);

            entity.Property(x => x.PublicAddress)
                .HasMaxLength(500);

            entity.Property(x => x.WorkingHours)
                .HasMaxLength(500);

            entity.Property(x => x.PublishedBy)
                .HasMaxLength(200);

            entity.Property(x => x.PublicationStatus)
                .HasConversion<string>()
                .HasMaxLength(20);

            entity.Property(x => x.Version)
                .IsConcurrencyToken();

            entity.Property(x => x.NotifyByEmail)
                .HasDefaultValue(true);

            entity.Property(x => x.NotifyByPush)
                .HasDefaultValue(true);

            entity.HasOne(x => x.OwnerUser)
                .WithOne()
                .HasForeignKey<Provider>(x => x.OwnerUserId)
                .OnDelete(DeleteBehavior.SetNull);
        });
modelBuilder.Entity<ProviderApplication>(entity =>
        {
            entity.HasIndex(x => x.Status);
            entity.HasIndex(x => x.CreatedAtUtc);
            entity.HasIndex(x => x.OwnerUserId);

            entity.HasOne(x => x.OwnerUser)
                .WithMany()
                .HasForeignKey(x => x.OwnerUserId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.Property(x => x.BusinessName)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(x => x.ShortDescription)
                .HasMaxLength(300)
                .IsRequired();

            entity.Property(x => x.CategorySlug)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(x => x.ServiceSlug)
                .HasMaxLength(150)
                .IsRequired();

            entity.Property(x => x.CitySlug)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(x => x.DistrictSlug)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(x => x.ApplicantName)
                .HasMaxLength(150)
                .IsRequired();

            entity.Property(x => x.Phone)
                .HasMaxLength(30)
                .IsRequired();

            entity.Property(x => x.Whatsapp)
                .HasMaxLength(30);

            entity.Property(x => x.Note)
                .HasMaxLength(2000);

            entity.Property(x => x.ReviewNote)
                .HasMaxLength(2000);

            entity.Property(x => x.Status)
                .HasConversion<string>()
                .HasMaxLength(20);

            entity.Property(x => x.Version)
                .IsConcurrencyToken();
        });

        modelBuilder.Entity<InvoiceSettings>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).ValueGeneratedNever();

            entity.Property(x => x.VatRate).HasPrecision(5, 2);

            entity.Property(x => x.MembershipDescription)
                .HasMaxLength(250).IsRequired();

            entity.Property(x => x.UpgradeDescription)
                .HasMaxLength(250).IsRequired();

            entity.ToTable("InvoiceSettings", table =>
            {
                table.HasCheckConstraint(
                    "CK_InvoiceSettings_SingleRow",
                    """ "Id" = 1 """);

                table.HasCheckConstraint(
                    "CK_InvoiceSettings_VatRate",
                    """ "VatRate" IS NULL OR ("VatRate" >= 0 AND "VatRate" <= 100) """);
            });
        });

        modelBuilder.Entity<Invoice>(entity =>
        {
            entity.HasKey(x => x.Id);

            entity.Property(x => x.Status).HasMaxLength(30).IsRequired();
            entity.Property(x => x.InvoiceType).HasMaxLength(20);
            entity.Property(x => x.InvoiceNumber).HasMaxLength(50);
            entity.Property(x => x.BillingSnapshotJson).IsRequired();
            entity.Property(x => x.ServiceDescription).HasMaxLength(250);
            entity.Property(x => x.Currency).HasMaxLength(3).IsRequired();

            entity.Property(x => x.NetAmount).HasPrecision(12, 2);
            entity.Property(x => x.VatRate).HasPrecision(5, 2);
            entity.Property(x => x.VatAmount).HasPrecision(12, 2);
            entity.Property(x => x.TotalAmount).HasPrecision(12, 2);

            entity.Property(x => x.InvoiceProvider).HasMaxLength(50).IsRequired();
            entity.Property(x => x.ExternalInvoiceId).HasMaxLength(200);
            entity.Property(x => x.Ettn).HasMaxLength(36);

            entity.HasIndex(x => x.MembershipOrderId).IsUnique();
            entity.HasIndex(x => x.InvoiceNumber).IsUnique();
            entity.HasIndex(x => x.Ettn).IsUnique();
            entity.HasIndex(x => new { x.InvoiceProvider, x.ExternalInvoiceId }).IsUnique();
            entity.HasIndex(x => new { x.Status, x.CreatedAtUtc });

            entity.HasOne(x => x.MembershipOrder)
                .WithMany()
                .HasForeignKey(x => x.MembershipOrderId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<BankAccountSettings>(entity =>
        {
            entity.HasKey(x => x.Id);

            entity.Property(x => x.BankName).HasMaxLength(150).IsRequired();
            entity.Property(x => x.AccountHolder).HasMaxLength(250).IsRequired();
            entity.Property(x => x.Iban).HasMaxLength(34).IsRequired();

            entity.HasIndex(x => x.IsActive)
                .IsUnique()
                .HasFilter("\"IsActive\" = TRUE");
        });

        modelBuilder.Entity<BillingInformation>(entity =>
        {
            entity.HasIndex(x => x.UserId).IsUnique();
            entity.Property(x => x.BillingType).HasMaxLength(20).IsRequired();
            entity.Property(x => x.NameOrTitle).HasMaxLength(250).IsRequired();
            entity.Property(x => x.FullName).HasMaxLength(200);
            entity.Property(x => x.TaxOffice).HasMaxLength(150);
            entity.Property(x => x.IdentityNumber).HasMaxLength(11);
            entity.Property(x => x.TaxNumber).HasMaxLength(10);
            entity.Property(x => x.Email).HasMaxLength(254).IsRequired();
            entity.Property(x => x.Phone).HasMaxLength(30).IsRequired();
            entity.Property(x => x.Address).HasMaxLength(500).IsRequired();
            entity.Property(x => x.City).HasMaxLength(100).IsRequired();
            entity.Property(x => x.District).HasMaxLength(100).IsRequired();
            entity.HasOne(x => x.User)
                .WithOne()
                .HasForeignKey<BillingInformation>(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<LegalAcceptance>(entity =>
        {
            entity.HasOne(x => x.MembershipOrder)
                .WithMany()
                .HasForeignKey(x => x.MembershipOrderId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => new
                { x.MembershipOrderId, x.DocumentCode })
                .IsUnique();
            entity.HasIndex(x => x.UserId);
            entity.HasIndex(x => x.AcceptedAtUtc);
            entity.HasIndex(x => new { x.UserId, x.DocumentCode });

            entity.Property(x => x.DocumentCode)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(x => x.DocumentVersion)
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(x => x.ActionType)
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(x => x.PlanCode)
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(x => x.PlanName)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(x => x.OriginalPrice)
                .HasPrecision(12, 2);

            entity.Property(x => x.DiscountAmount)
                .HasPrecision(12, 2);

            entity.Property(x => x.FinalPrice)
                .HasPrecision(12, 2);

            entity.Property(x => x.PromotionCode)
                .HasMaxLength(100);

            entity.HasOne(x => x.User)
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<AdminAuditLog>(entity =>
        {
            entity.HasIndex(x => x.CreatedAtUtc);
            entity.HasIndex(x => x.Action);
            entity.HasIndex(x => x.EntityType);
            entity.HasIndex(x => x.AdminUserId);

            entity.Property(x => x.AdminEmail)
                .HasMaxLength(254)
                .IsRequired();

            entity.Property(x => x.Action)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(x => x.EntityType)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(x => x.EntityId)
                .HasMaxLength(100);

            entity.Property(x => x.EntityName)
                .HasMaxLength(300);

            entity.Property(x => x.Details)
                .HasMaxLength(2000);
        });
        modelBuilder.Entity<AppUser>(entity =>
        {
            entity.HasIndex(x => x.NormalizedEmail).IsUnique();

            entity.HasIndex(x => x.NormalizedPhoneNumber)
                .IsUnique();

            entity.Property(x => x.Email)
                .HasMaxLength(254)
                .IsRequired();

            entity.Property(x => x.NormalizedEmail)
                .HasMaxLength(254)
                .IsRequired();

            entity.Property(x => x.PhoneNumber)
                .HasMaxLength(30);

            entity.Property(x => x.NormalizedPhoneNumber)
                .HasMaxLength(20);

            entity.Property(x => x.PasswordHash)
                .HasMaxLength(1000)
                .IsRequired();

            entity.Property(x => x.DisplayName)
                .HasMaxLength(150)
                .IsRequired();

            entity.Property(x => x.WhatsAppNumber)
                .HasMaxLength(30);

            entity.Property(x => x.Neighborhood)
                .HasMaxLength(150);

            entity.Property(x => x.Street)
                .HasMaxLength(200);

            entity.Property(x => x.BuildingNo)
                .HasMaxLength(30);

            entity.Property(x => x.ApartmentNo)
                .HasMaxLength(30);

            entity.Property(x => x.OpenAddress)
                .HasMaxLength(500);

            entity.Property(x => x.Role)
                .HasConversion<string>()
                .HasMaxLength(20);

            entity.Property(x => x.ReceiveApplicationEmailNotifications)
                .HasDefaultValue(false);

            entity.Property(x => x.ReceiveApplicationPushNotifications)
                .HasDefaultValue(false);
        });



        modelBuilder.Entity<PromotionOrganization>(entity =>
        {
            entity.HasIndex(x => x.Name);

            entity.Property(x => x.Name)
                .HasMaxLength(250)
                .IsRequired();

            entity.Property(x => x.Type)
                .HasMaxLength(30)
                .IsRequired();

            entity.Property(x => x.ContactName)
                .HasMaxLength(150);

            entity.Property(x => x.ContactPhone)
                .HasMaxLength(30);

            entity.Property(x => x.ContactEmail)
                .HasMaxLength(254);

            entity.Property(x => x.Notes)
                .HasMaxLength(2000);
        });

        modelBuilder.Entity<PromotionCampaign>(entity =>
        {
            entity.HasIndex(x => x.OrganizationId);
            entity.HasIndex(x => new { x.IsActive, x.ExpiresAtUtc });

            entity.Property(x => x.Name)
                .HasMaxLength(250)
                .IsRequired();

            entity.Property(x => x.CodePrefix)
                .HasMaxLength(20)
                .IsRequired();

            entity.Property(x => x.Description)
                .HasMaxLength(1000);

            entity.Property(x => x.DiscountType)
                .HasMaxLength(20)
                .IsRequired();

            entity.Property(x => x.DiscountValue)
                .HasPrecision(12, 2);

            entity.Property(x => x.PlanCode)
                .HasMaxLength(50);

            entity.HasOne<PromotionOrganization>()
                .WithMany()
                .HasForeignKey(x => x.OrganizationId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<PromotionCode>(entity =>
        {
            entity.HasIndex(x => x.Code).IsUnique();
            entity.HasIndex(x => x.CampaignId);
            entity.HasIndex(x => x.UsedByUserId);
            entity.HasIndex(x => new { x.IsActive, x.ExpiresAtUtc });
            entity.HasIndex(x => new { x.CampaignId, x.UsedCount });

            entity.Property(x => x.Code)
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(x => x.Description)
                .HasMaxLength(500);

            entity.Property(x => x.DiscountType)
                .HasMaxLength(20)
                .IsRequired();

            entity.Property(x => x.DiscountValue)
                .HasPrecision(12, 2);

            entity.Property(x => x.PlanCode)
                .HasMaxLength(50);

            entity.HasOne<PromotionCampaign>()
                .WithMany()
                .HasForeignKey(x => x.CampaignId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<AppUser>()
                .WithMany()
                .HasForeignKey(x => x.UsedByUserId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<PromotionUsage>(entity =>
        {
            entity.HasIndex(x => x.PromotionCodeId).IsUnique();
            entity.HasIndex(x => x.CampaignId);
            entity.HasIndex(x => x.OrganizationId);
            entity.HasIndex(x => x.UserId);
            entity.HasIndex(x => x.UsedAtUtc);
            entity.HasIndex(x => x.PaymentStatus);

            entity.Property(x => x.UserDisplayName)
                .HasMaxLength(150);

            entity.Property(x => x.UserEmail)
                .HasMaxLength(254);

            entity.Property(x => x.PlanCode)
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(x => x.OriginalPrice)
                .HasPrecision(12, 2);

            entity.Property(x => x.DiscountAmount)
                .HasPrecision(12, 2);

            entity.Property(x => x.FinalPrice)
                .HasPrecision(12, 2);

            entity.Property(x => x.PaymentStatus)
                .HasMaxLength(30)
                .IsRequired();

            entity.HasOne<PromotionCode>()
                .WithMany()
                .HasForeignKey(x => x.PromotionCodeId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<PromotionCampaign>()
                .WithMany()
                .HasForeignKey(x => x.CampaignId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne<PromotionOrganization>()
                .WithMany()
                .HasForeignKey(x => x.OrganizationId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne<AppUser>()
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.SetNull);
        });
        modelBuilder.Entity<MembershipPlan>(entity =>
        {
            entity.HasIndex(x => x.Code).IsUnique();
            entity.HasIndex(x => new { x.IsActive, x.SortOrder });

            entity.Property(x => x.Code)
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(x => x.Name)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(x => x.Description)
                .HasMaxLength(500)
                .IsRequired();

            entity.Property(x => x.AnnualPrice)
                .HasPrecision(12, 2);

            entity.Property(x => x.CampaignName)
                .HasMaxLength(150);

            entity.Property(x => x.CampaignDiscountPercent)
                .HasPrecision(5, 2);


            entity.Property(x => x.ServiceLimit)
                .IsRequired();
        });

        modelBuilder.Entity<ProviderMembershipPeriod>(entity =>
        {
            entity.HasKey(x => x.Id);

            entity.HasIndex(x => x.MembershipOrderId)
                .IsUnique();

            entity.HasIndex(x => new
            {
                x.ProviderMembershipId,
                x.StartsAtUtc
            }).IsUnique();

            entity.HasIndex(x => new
            {
                x.AppliedAtUtc,
                x.StartsAtUtc
            });

            entity.Property(x => x.AnnualPriceSnapshot)
                .HasPrecision(12, 2);

            entity.Property(x => x.PaidAmount)
                .HasPrecision(12, 2);

            entity.HasOne(x => x.ProviderMembership)
                .WithMany()
                .HasForeignKey(x => x.ProviderMembershipId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.MembershipOrder)
                .WithMany()
                .HasForeignKey(x => x.MembershipOrderId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Plan)
                .WithMany()
                .HasForeignKey(x => x.PlanId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ProviderMembership>(entity =>
        {
            entity.HasIndex(x => x.IsActive);

            entity.HasIndex(x => x.ProviderId)
                .IsUnique()
                .HasFilter("\"IsActive\" = TRUE");

            entity.HasIndex(x => x.UserId)
                .IsUnique()
                .HasFilter("\"IsActive\" = TRUE");

            entity.HasIndex(x => new
            {
                x.ProviderId,
                x.UserId
            }).IsUnique();

            entity.Property(x => x.AnnualPriceSnapshot)
                .HasPrecision(12, 2);

            entity.HasOne(x => x.Provider)
                .WithMany()
                .HasForeignKey(x => x.ProviderId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.User)
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.Plan)
                .WithMany(x => x.Memberships)
                .HasForeignKey(x => x.PlanId)
                .OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<AccountVerificationCode>(entity =>
        {
            entity.HasIndex(x => new
            {
                x.UserId,
                x.Purpose,
                x.Channel,
                x.CreatedAtUtc
            });

            entity.Property(x => x.Purpose)
                .HasConversion<string>()
                .HasMaxLength(50);

            entity.Property(x => x.Channel)
                .HasConversion<string>()
                .HasMaxLength(20);

            entity.Property(x => x.CodeHash)
                .HasMaxLength(128)
                .IsRequired();

            entity.Property(x => x.PendingEmail)
                .HasMaxLength(254);

            entity.Property(x => x.PendingPhoneNumber)
                .HasMaxLength(30);

            entity.Property(x => x.PendingWhatsAppNumber)
                .HasMaxLength(30);

            entity.HasOne(x => x.User)
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<NeedRequest>(entity =>
        {
            entity.HasIndex(x => x.OwnerUserId);
            entity.HasIndex(x => x.Status);
            entity.HasIndex(x => x.TrackingExpiresAtUtc);

            entity.HasIndex(x => x.DistributionStage);

            entity.Property(x => x.DistributionEnabled)
                .HasDefaultValue(false);

            entity.Property(x => x.DistributionStage)
                .HasMaxLength(20)
                .HasDefaultValue("District");

            entity.Property(x => x.AcceptingNewOffers)
                .HasDefaultValue(true);

            entity.HasIndex(x => x.TargetProviderId);
            entity.HasIndex(x => x.CategoryLibraryWorkId);

            entity.HasOne(x => x.CategoryLibraryWork)
                .WithMany()
                .HasForeignKey(x => x.CategoryLibraryWorkId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.Property(x => x.IsActive)
                .HasDefaultValue(true);
entity.Property(x => x.Title)
                .HasMaxLength(150)
                .IsRequired();

            entity.Property(x => x.Description)
                .HasMaxLength(2000)
                .IsRequired();

            entity.Property(x => x.Category)
                .HasMaxLength(150)
                .IsRequired();

            entity.Property(x => x.City)
                .HasMaxLength(150)
                .IsRequired();

            entity.Property(x => x.District)
                .HasMaxLength(150)
                .IsRequired();

            entity.Property(x => x.CategorySlug)
                .HasMaxLength(100);

            entity.Property(x => x.ServiceSlug)
                .HasMaxLength(150);

            entity.Property(x => x.CitySlug)
                .HasMaxLength(100);

            entity.Property(x => x.DistrictSlug)
                .HasMaxLength(100);

            entity.Property(x => x.Status)
                .HasConversion<string>()
                .HasMaxLength(20);

            entity.HasOne(x => x.OwnerUser)
                .WithMany()
                .HasForeignKey(x => x.OwnerUserId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(x => x.TargetProvider)
                .WithMany()
                .HasForeignKey(x => x.TargetProviderId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<NeedJob>(entity =>
        {
            entity.HasKey(x => x.Id);

            entity.HasIndex(x => x.ProviderOfferId).IsUnique();
            entity.HasIndex(x => x.NeedRequestId);
            entity.HasIndex(x => x.ProviderId);
            entity.HasIndex(x => x.Status);

            entity.Property(x => x.Status)
                .HasMaxLength(30)
                .IsRequired();

            entity.Property(x => x.DisputeReason)
                .HasMaxLength(4000);

            entity.HasOne(x => x.NeedRequest)
                .WithMany()
                .HasForeignKey(x => x.NeedRequestId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.ProviderOffer)
                .WithMany()
                .HasForeignKey(x => x.ProviderOfferId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Provider)
                .WithMany()
                .HasForeignKey(x => x.ProviderId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ProviderOffer>(entity =>
        {
            entity.HasIndex(x => new
            {
                x.NeedRequestId,
                x.ProviderId
            }).IsUnique();

            entity.HasIndex(x => x.Status);
entity.Property(x => x.Message)
                .HasMaxLength(2000)
                .IsRequired();

            entity.Property(x => x.Price)
                .HasPrecision(12, 2);

            entity.Property(x => x.Status)
                .HasConversion<string>()
                .HasMaxLength(20);

            entity.HasOne(x => x.NeedRequest)
                .WithMany(x => x.Offers)
                .HasForeignKey(x => x.NeedRequestId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.Provider)
                .WithMany()
                .HasForeignKey(x => x.ProviderId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ProviderReview>(entity =>
        {
            entity.HasIndex(x => x.NeedRequestId).IsUnique();
            entity.HasIndex(x => x.ProviderInteractionId).IsUnique();
            entity.HasIndex(x => x.ProviderId);
            entity.HasIndex(x => x.UserId);

            entity.Property(x => x.Rating)
                .IsRequired();

            entity.Property(x => x.Comment)
                .HasMaxLength(2000)
                .IsRequired();

            entity.HasOne(x => x.NeedRequest)
                .WithMany()
                .HasForeignKey(x => x.NeedRequestId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.ProviderInteraction)
                .WithMany()
                .HasForeignKey(x => x.ProviderInteractionId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.Provider)
                .WithMany()
                .HasForeignKey(x => x.ProviderId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.User)
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ProviderInteraction>(entity =>
        {
            entity.HasKey(x => x.Id);

            entity.Property(x => x.Channel)
                .HasMaxLength(30)
                .IsRequired();

            entity.Property(x => x.Source)
                .HasMaxLength(30)
                .IsRequired();

            entity.Property(x => x.Status)
                .HasMaxLength(30)
                .IsRequired();

            entity.Property(x => x.NoServiceReason)
                .HasMaxLength(80);

            entity.HasIndex(x => new
            {
                x.UserId,
                x.CreatedAtUtc
            });

            entity.HasIndex(x => new
            {
                x.ProviderId,
                x.CreatedAtUtc
            });

            entity.HasIndex(x => new
            {
                x.UserId,
                x.ProviderId,
                x.Status,
                x.CreatedAtUtc
            });

            entity.HasOne(x => x.Provider)
                .WithMany()
                .HasForeignKey(x => x.ProviderId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.User)
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Notification>(entity =>
        {
            entity.HasIndex(x => new
            {
                x.UserId,
                x.IsRead,
                x.CreatedAtUtc
            });

            entity.Property(x => x.EventType)
                .HasMaxLength(80)
                .IsRequired();

            entity.Property(x => x.Title)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(x => x.Message)
                .HasMaxLength(1000)
                .IsRequired();

            entity.Property(x => x.Link)
                .HasMaxLength(500);

            entity.HasOne(x => x.User)
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}