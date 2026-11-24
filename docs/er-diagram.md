# TradeSphere entity relationships

Identity generates `AspNetUsers`, `AspNetRoles`, and its join/claim/login/token tables. All application user foreign keys reference `AspNetUsers.Id`.

```mermaid
erDiagram
    AspNetUsers ||--|| Wallets : owns
    AspNetUsers ||--o{ PortfolioHoldings : holds
    AspNetUsers ||--o{ Transactions : executes
    AssetCategories ||--o{ Assets : classifies
    Assets ||--o{ PortfolioHoldings : represents
    Assets ||--o{ Transactions : traded
    AspNetUsers ||--o{ AspNetUserRoles : assigned
    AspNetRoles ||--o{ AspNetUserRoles : includes
    AspNetUsers ||--o{ AspNetUserClaims : claims
    AspNetUsers ||--o{ AspNetUserLogins : logins
    AspNetUsers ||--o{ AspNetUserTokens : tokens
    AspNetRoles ||--o{ AspNetRoleClaims : claims
    AspNetUsers {
        nvarchar450 Id PK
        nvarchar256 Email
        nvarchar256 NormalizedEmail UK
        nvarchar100 FullName
        nvarchar PasswordHash
        nvarchar SecurityStamp
        bit IsActive
        datetime2 CreatedAt
    }
    AssetCategories {
        int Id PK
        nvarchar50 Name UK
        nvarchar500 Description
    }
    Assets {
        int Id PK
        int CategoryId FK
        nvarchar12 Symbol UK
        nvarchar100 Name
        nvarchar2000 Description
        decimal19_4 CurrentPrice
        nvarchar32 PriceSource
        datetime2 PriceUpdatedAt
        datetime2 CreatedAt
    }
    Wallets {
        int Id PK
        nvarchar450 UserId FK,UK
        decimal19_4 Balance
    }
    PortfolioHoldings {
        int Id PK
        nvarchar450 UserId FK
        int AssetId FK
        decimal19_8 Quantity
        decimal19_8 AveragePurchasePrice
    }
    Transactions {
        bigint Id PK
        nvarchar450 UserId FK
        int AssetId FK
        nvarchar4 Type
        decimal19_8 Quantity
        decimal19_4 UnitPrice
        decimal19_4 TotalAmount
        datetime2 CreatedAt
    }
    AspNetRoles {
        nvarchar450 Id PK
        nvarchar256 NormalizedName UK
    }
    AspNetUserRoles {
        nvarchar450 UserId PK,FK
        nvarchar450 RoleId PK,FK
    }
    AspNetUserClaims {
        int Id PK
        nvarchar450 UserId FK
    }
    AspNetUserLogins {
        nvarchar LoginProvider PK
        nvarchar ProviderKey PK
        nvarchar450 UserId FK
    }
    AspNetUserTokens {
        nvarchar450 UserId PK,FK
        nvarchar LoginProvider PK
        nvarchar Name PK
    }
    AspNetRoleClaims {
        int Id PK
        nvarchar450 RoleId FK
    }
```

`PortfolioHoldings(UserId, AssetId)` is unique. Money is `decimal(19,4)`; quantities and weighted average costs are `decimal(19,8)`. CHECK constraints prohibit negative wallet balances, nonpositive prices/quantities, and invalid trade types. Foreign keys restrict deletion of referenced financial records. Historical trades keep their executed unit price and total when an administrator changes an asset’s current price.
