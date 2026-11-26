import XCTest
@testable import ComputerTempMac

final class SMCReaderTests: XCTestCase {
    func testPrefersKnownCpuSensorInsteadOfAveragingSensors() {
        let temperature = SMCReader.preferredCpuTemperature(in: [
            "TC0P": 70.0,
            "TC0D": 80.0,
            "TC0E": 95.0,
            "Tp09": 85.0
        ])

        XCTAssertEqual(temperature, 80.0)
    }

    func testUsesAppleSiliconPreferredKeyWhenPackageKeyIsUnavailable() {
        let temperature = SMCReader.preferredCpuTemperature(in: [
            "Tp09": 85.0,
            "Tp0D": 75.0
        ])

        XCTAssertEqual(temperature, 75.0)
    }

    func testReturnsNilWhenNoRecognizedCpuKeyIsAvailable() {
        XCTAssertNil(SMCReader.preferredCpuTemperature(in: [
            "TC0E": 95.0,
            "Tp09": 82.0
        ]))
    }
}
