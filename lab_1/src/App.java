import java.util.ArrayList;
import java.util.Arrays;
import java.util.List;
import java.io.BufferedReader;
import java.io.FileOutputStream;
import java.io.FileInputStream;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Path;

public class App {
    private static final int[] MASTER_KEY = {0x1A2B, 0x3C4D, 0x5E6F, 0x7A8B, 0x9C0D, 0xE1F2, 0xA3B4, 0xC5D6};
    private static final int ROUNDS = 5;
   
    private static final int[] IV = {0xAAAA, 0xBBBB, 0xCCCC, 0xDDDD, 0xEEEE, 0xFFFF, 0x1111, 0x2222};

    public static void main(String[] args) throws Exception {
        List<String> text = new ArrayList<>();
        readTxt(text);
        String mode = "CBC"; 
        System.out.println("Выбранный режим: " + mode);

        processForFeistel(text, mode);
        decryptFile("encrypted.bin", "decrypted.txt", mode);
    }

    public static void readTxt(List<String> text) {
        Path path = Path.of("text.txt");
        try (BufferedReader reader = Files.newBufferedReader(path)) {
            String line;
            while ((line = reader.readLine()) != null) {
                text.add(line);
            }
        } catch (Exception e) {
            e.printStackTrace();
        }
    }

    public static void processForFeistel(List<String> text, String mode) {
        String fullText = String.join("\n", text);
        byte[] allBytes = fullText.getBytes(StandardCharsets.UTF_8);
        int byteLength = allBytes.length;
        int paddingLength = (16 - (byteLength % 16)) % 16;
        byte[] paddedBytes = Arrays.copyOf(allBytes, byteLength + paddingLength);
        System.out.println("Общий размер данных после выравнивания: " + paddedBytes.length + " байт.");

        List<Integer> encryptedData = new ArrayList<>();
        
        int[] prevCipherBlock = Arrays.copyOf(IV, 8);

        for (int i = 0; i < paddedBytes.length; i += 16) {
            byte[] block128 = Arrays.copyOfRange(paddedBytes, i, i + 16);
            int[] subBlocks16 = new int[8];
            
            for (int j = 0; j < 16; j += 2) {
                int byte1 = block128[j] & 0xFF;
                int byte2 = block128[j + 1] & 0xFF;
                subBlocks16[j / 2] = (byte1 << 8) | byte2;
            }

            int[] encryptedBlock = new int[8];

            if (mode.equalsIgnoreCase("CBC")) {
                int[] xorInput = new int[8];
                for (int b = 0; b < 8; b++) {
                    xorInput[b] = subBlocks16[b] ^ prevCipherBlock[b];
                }
                encryptedBlock = runFeistel(xorInput);
                prevCipherBlock = Arrays.copyOf(encryptedBlock, 8);

            } else if (mode.equalsIgnoreCase("CFB")) {
                int[] queueOutput = runFeistel(prevCipherBlock);
                for (int b = 0; b < 8; b++) {
                    encryptedBlock[b] = subBlocks16[b] ^ queueOutput[b];
                }
                prevCipherBlock = Arrays.copyOf(encryptedBlock, 8);
            }

            for (int subBlock : encryptedBlock) {
                encryptedData.add(subBlock);
            }
        }

        saveEncryptedFile("encrypted.bin", encryptedData);
    }

    public static void decryptFile(String inputFile, String outputFile, String mode) {
        List<Integer> encryptedBlocks = new ArrayList<>();
        try (FileInputStream fis = new FileInputStream(inputFile)) {
            int byte1, byte2;
            while ((byte1 = fis.read()) != -1 && (byte2 = fis.read()) != -1) {
                int block16 = ((byte1 & 0xFF) << 8) | (byte2 & 0xFF);
                encryptedBlocks.add(block16);
            }
        } catch (Exception e) {
            System.out.println("Ошибка чтения зашифрованного файла: " + e.getMessage());
            return;
        }

        List<Byte> decryptedBytesList = new ArrayList<>();
        int[] prevCipherBlock = Arrays.copyOf(IV, 8);

        for (int i = 0; i < encryptedBlocks.size(); i += 8) {
            int[] currentBlock = new int[8];
            for (int j = 0; j < 8; j++) {
                currentBlock[j] = encryptedBlocks.get(i + j);
            }

            int[] decryptedBlock = new int[8];

            if (mode.equalsIgnoreCase("CBC")) {
                int[] feistelOutput = Arrays.copyOf(currentBlock, 8);
                for (int r = ROUNDS - 1; r >= 0; r--) {
                    int rKey = getRoundKey(MASTER_KEY, r);
                    feistelOutput = feistelDecryptRound(feistelOutput, rKey);
                }
                for (int b = 0; b < 8; b++) {
                    decryptedBlock[b] = feistelOutput[b] ^ prevCipherBlock[b];
                }
                prevCipherBlock = Arrays.copyOf(currentBlock, 8);

            } else if (mode.equalsIgnoreCase("CFB")) {
                int[] queueOutput = runFeistel(prevCipherBlock);
                for (int b = 0; b < 8; b++) {
                    decryptedBlock[b] = currentBlock[b] ^ queueOutput[b];
                }
                prevCipherBlock = Arrays.copyOf(currentBlock, 8);
            }

            for (int subBlock : decryptedBlock) {
                decryptedBytesList.add((byte) ((subBlock >>> 8) & 0xFF));
                decryptedBytesList.add((byte) (subBlock & 0xFF));
            }
        }

        byte[] decryptedBytes = new byte[decryptedBytesList.size()];
        int actualLength = 0;
        for (int i = 0; i < decryptedBytes.length; i++) {
            byte b = decryptedBytesList.get(i);
            decryptedBytes[i] = b;
            if (b != 0) {
                actualLength = i + 1;
            }
        }
        
        byte[] cleanBytes = Arrays.copyOf(decryptedBytes, actualLength);
        String decryptedText = new String(cleanBytes, StandardCharsets.UTF_8);

        try {
            Files.writeString(Path.of(outputFile), decryptedText);
            System.out.println("[Успешно] Файл расшифрован в режиме " + mode + " и сохранен в: " + outputFile);
            System.out.println("Содержимое расшифрованного файла:\n" + decryptedText);
        } catch (Exception e) {
            System.out.println("Ошибка записи расшифрованного файла: " + e.getMessage());
        }
    }

    public static int[] feistelDecryptRound(int[] nextM, int roundKey) {
        int out4 = nextM[0];
        int out5 = nextM[1];
        int out6 = nextM[2];
        int out7 = nextM[3];
        int out0 = nextM[4];
        int out1 = nextM[5];
        int out2 = nextM[6];
        int out3 = nextM[7];
        int[] m = new int[8];
        m[6] = out7 ^ roundKey;
        m[4] = shiftLeft16(out6, 6);
        m[3] = (~out5) & 0xFFFF;
        m[5] = out2 ^ out6;
        int x1_f2 = out7;
        int x2_f2 = out5;
        int x3_f2 = out6;
        m[7] = out0 ^ F2(x1_f2, x2_f2, x3_f2);
        m[2] = shiftLeft16(out1, 6);
        m[0] = shiftRight16(out3, 7);
        int x1_f1 = m[3];
        int x2_f1 = m[0];
        int x3_f1 = m[5];
        m[1] = out4 ^ F1(x1_f1, x2_f1, x3_f1);

        return m;
    }

    public static int[] runFeistel(int[] subBlocks16, int[] key) {
        int[] currentBlock = Arrays.copyOf(subBlocks16, 8);
        for (int r = 0; r < ROUNDS; r++) {
            int rKey = getRoundKey(MASTER_KEY, r);
            currentBlock = feistelRound(currentBlock, rKey);
        }
        return currentBlock;
    }

    public static int[] feistelRound(int[] m, int roundKey) {
        int x1_f1 = m[3];
        int x2_f1 = m[0];
        int x3_f1 = m[5];
        
        int out4 = m[1] ^ F1(x1_f1, x2_f1, x3_f1);
        int out3 = shiftLeft16(m[0], 7);
        int out1 = shiftRight16(m[2], 6);
        
        int not_m3 = (~m[3]) & 0xFFFF;
        int out5 = not_m3;
        
        int shifted_m4 = shiftRight16(m[4], 6);
        int out6 = shifted_m4;
        int out2 = m[5] ^ shifted_m4;
        
        int xored_m6 = m[6] ^ roundKey;
        int out7 = xored_m6;
        
        int x1_f2 = xored_m6;
        int x2_f2 = not_m3;
        int x3_f2 = shifted_m4;
        int out0 = m[7] ^ F2(x1_f2, x2_f2, x3_f2); 

        int[] nextM = new int[8];
        nextM[4] = out0;
        nextM[5] = out1;
        nextM[6] = out2;
        nextM[7] = out3;
        nextM[0] = out4;
        nextM[1] = out5;
        nextM[2] = out6;
        nextM[3] = out7;

        return nextM;
    }

    private static int shiftLeft16(int val, int count) {
        count %= 16;
        return ((val << count) | (val >>> (16 - count))) & 0xFFFF;
    }

    private static int shiftRight16(int val, int count) {
        count %= 16;
        return ((val >>> count) | (val << (16 - count))) & 0xFFFF;
    }

    private static int F1(int x1, int x2, int x3) {
        int notX1 = (~x1) & 0xFFFF;
        int shiftedX2 = shiftRight16(x2, 5);
        int sum = (notX1 + shiftedX2) & 0xFFFF;
        return (sum * x3) & 0xFFFF;
    }

    private static int F2(int x1, int x2, int x3) {
        int part1 = shiftLeft16(x1, 2);
        int part2 = (shiftRight16(x2, 8) + x3) & 0xFFFF;
        return (part1 ^ part2) & 0xFFFF;
    }

    private static int getRoundKey(int[] masterKey, int i) {
        int K_part1 = masterKey[i % 8];
        int K_part2 = masterKey[(i + 1) % 8];
        
        int right = shiftRight16(K_part1, i * 3);
        int left = shiftLeft16(K_part2, i + 11);
        return (right ^ left) & 0xFFFF;
    }   
    private static void saveEncryptedFile(String fileName, List <Integer> encryptedData) {
        try (FileOutputStream fos = new FileOutputStream(fileName)) {
            for (int block16bit : encryptedData) {
                byte highByte = (byte) ((block16bit >>> 8) & 0xFF);
                byte lowByte = (byte) (block16bit & 0xFF);
                fos.write(highByte);
                fos.write(lowByte);
            }
            System.out.println("[Успешно] Данпные записаны в файл: " + fileName);
        } catch (Exception e) {
        e.printStackTrace();
        }
    }
}