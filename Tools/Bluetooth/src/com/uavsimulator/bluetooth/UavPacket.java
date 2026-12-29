package com.uavsimulator.bluetooth;

public final class UavPacket {
    private UavPacket() { }

    public static boolean isValid(String line) {
        if (line == null || line.length() > 96 || !line.startsWith("UAV1,") || !line.endsWith("\n")) return false;
        int star = line.indexOf('*');
        if (star < 0 || star != line.length() - 4) return false;
        int checksum = 0;
        for (int i = 0; i < star; i++) {
            char c = line.charAt(i);
            if (c < 32 || c > 126) return false;
            checksum ^= c;
        }
        int expected;
        try { expected = Integer.parseInt(line.substring(star + 1, star + 3), 16); }
        catch (NumberFormatException e) { return false; }
        if (checksum != expected) return false;
        String[] fields = line.substring(0, star).split(",", -1);
        if (fields.length != 10 || !"UAV1".equals(fields[0])) return false;
        for (int i = 1; i < fields.length; i++) {
            if (fields[i].length() == 0 || fields[i].length() > 5) return false;
            for (int j = 0; j < fields[i].length(); j++)
                if (fields[i].charAt(j) < '0' || fields[i].charAt(j) > '9') return false;
            int value;
            try { value = Integer.parseInt(fields[i]); }
            catch (NumberFormatException e) { return false; }
            if (value < 0 || value > (i == 1 ? 65535 : 1000)) return false;
        }
        return true;
    }
}
