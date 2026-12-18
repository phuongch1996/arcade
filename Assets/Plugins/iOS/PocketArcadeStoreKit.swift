import StoreKit

@_cdecl("PocketArcadeRestorePurchases")
public func pocketArcadeRestorePurchases(_ report: @escaping @convention(c) (Int32) -> Void) {
    Task { @MainActor in
        do {
            try await AppStore.sync()
            for await entitlement in Transaction.currentEntitlements {
                if case .verified = entitlement {
                    report(1)
                    return
                }
            }
            report(0)
        } catch StoreKitError.userCancelled {
            report(2)
        } catch {
            report(-1)
        }
    }
}
