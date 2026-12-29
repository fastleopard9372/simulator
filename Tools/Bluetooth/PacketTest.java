import com.uavsimulator.bluetooth.UavPacket;

public final class PacketTest {
    private static String packet(String payload) {
        int crc = 0;
        for (int i = 0; i < payload.length(); i++) crc ^= payload.charAt(i);
        return payload + "*" + String.format("%02X", crc) + "\n";
    }
    private static void check(boolean condition, String name) {
        if (!condition) throw new AssertionError(name);
    }
    public static void main(String[] args) {
        String good = packet("UAV1,65535,0,500,1000,500,0,1000,0,1000");
        check(UavPacket.isValid(good), "valid packet");
        check(!UavPacket.isValid(good.replaceFirst("500", "501")), "checksum");
        check(!UavPacket.isValid(packet("UAV2,1,0,0,0,0,0,0,0,0")), "version");
        check(!UavPacket.isValid(packet("UAV1,1,1001,0,0,0,0,0,0,0")), "range");
        check(!UavPacket.isValid(packet("UAV1,1,0,0,0,0,0,0,0")), "count");
        check(!UavPacket.isValid(packet("UAV1,1,0,0,0,0,0,0,0,-1")), "negative");
        check(!UavPacket.isValid(good.substring(0, good.length() - 1)), "framing");
        System.out.println("Packet tests passed: 7");
    }
}
