# Publishing Capstan to the Microsoft Store

These are the steps only you can do in Partner Center. Everything else (the package, listing text, privacy policy) is in this repo.

## 1. Confirm your developer account

1. Go to https://aka.ms/submitwindowsapp and sign in with your Microsoft account.
2. If you see the **Apps and games** workspace, you're registered. If not, sign up free at https://storedeveloper.microsoft.com (individual accounts have no fee).

## 2. Set up payouts (needed to sell)

1. In Partner Center, open **Account settings > Payout and tax**.
2. Add a payout account (bank or PayPal) and fill in the tax profile (W-9 for US).
3. Microsoft keeps 15% of app sales made through its checkout.

## 3. Reserve the name

1. **Apps and games > New product > MSIX or PWA app**.
2. Reserve the name **Capstan**. If it's taken, try "Capstan Keyboard" (then update `DisplayName` in `packaging/Package.appxmanifest` to match).

## 4. Give the build your app identity

1. Open the new product, then **Product management > Product identity**.
2. Copy these three values:
   - `Package/Identity/Name`
   - `Package/Identity/Publisher` (starts with `CN=`)
   - `Package/Properties/PublisherDisplayName`
3. In GitHub, open the repo's **Settings > Secrets and variables > Actions > Variables** and add:
   - `STORE_IDENTITY_NAME`
   - `STORE_PUBLISHER`
   - `STORE_PUBLISHER_DISPLAY_NAME`

## 5. Build the package

1. Bump `<Version>` in `Capstan.csproj` if needed, then push a tag, e.g. `git tag v1.1.0 && git push origin v1.1.0`.
2. When the **Build** workflow finishes, download its artifact. It contains `Capstan_1.1.0.0.msixbundle` (for the Store) and a portable zip (attached to the GitHub release).

Do not sign the bundle; the Store signs it. To try the package on your own PC first, run this on Windows:

```powershell
./packaging/build-msix.ps1 -Version 1.1.0 -IdentityName "<name>" -Publisher "<CN=...>" -PublisherDisplayName "<name>" -SignForLocalTest
```

## 6. Create the submission

Open the product and click **Start submission**, then fill in each section:

- **Pricing and availability**: base price **$10 USD** (Partner Center sets prices by tier; pick $9.99 or $10.00, whichever is listed). Other markets get matching local prices automatically. A free trial (for example 7 days) is optional but helps sales of paid utilities. Markets: all.
- **Properties**: category Productivity (or Utilities & tools). Privacy policy URL: `https://github.com/ciscoriordan/capstan/blob/main/PRIVACY.md`. Support: `https://github.com/ciscoriordan/capstan/issues`.
- **Age ratings**: complete the questionnaire. Capstan has no user-generated content, no sharing, no purchases inside the app, and no online features, so it should come out as 3+ / Everyone.
- **Packages**: upload the `.msixbundle`. Device family: Windows 10/11 Desktop.
- **Store listings > English (United States)**: copy from `store/listing.md`, and upload screenshots (at least one, 1366x768 or larger).
- **Submission options**: paste the runFullTrust justification and the certification notes from `store/listing.md`.

Submit. Certification usually takes 1 to 3 business days.

## Things certification may ask about

- **Keyboard hook**: be upfront that it watches keys to react to Caps Lock and held letters, and stores nothing. The listing text and privacy policy already say this.
- **Country flags**: the layout list shows a country flag next to each layout. Flags for disputed regions can draw objections in some markets. If certification flags this, remove those markets or hide flags.
