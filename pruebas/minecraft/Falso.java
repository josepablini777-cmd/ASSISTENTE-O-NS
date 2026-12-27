import java.io.*; import java.net.*; import java.nio.file.*;
/** un servidor de Minecraft de mentira: dice lo mismo que el de verdad por la consola. Modo en modo.txt: bien | cae | puerto | lento */
public class Falso {
  static void d(String t) { System.out.println("[12:00:00] [Server thread/INFO]: " + t); System.out.flush(); }
  public static void main(String[] a) throws Exception {
    String modo = Files.exists(Paths.get("modo.txt")) ? new String(Files.readAllBytes(Paths.get("modo.txt"))).trim() : "bien";
    java.util.Properties p = new java.util.Properties(); try (Reader r = new InputStreamReader(new FileInputStream("server.properties"), "UTF-8")) { p.load(r); }
    d("Starting minecraft server version falso"); d("MOTD=" + p.getProperty("motd") + " IP=" + p.getProperty("server-ip") + " PUERTO=" + p.getProperty("server-port") + " RAM=" + Runtime.getRuntime().maxMemory() / 1048576);
    if (modo.equals("puerto")) { d("**** FAILED TO BIND TO PORT!"); System.exit(1); }
    ServerSocket s = new ServerSocket(Integer.parseInt(p.getProperty("server-port")), 5, InetAddress.getByName("127.0.0.1"));
    new File("world/region").mkdirs(); Files.write(Paths.get("world/level.dat"), "nivel".getBytes()); Files.write(Paths.get("world/region/r.0.0.mca"), new byte[300000]); RandomAccessFile lk = new RandomAccessFile("world/session.lock", "rw"); lk.getChannel().lock();
    Thread.sleep(400); d("Done (1.234s)! For help, type \"help\"");
    BufferedReader in = new BufferedReader(new InputStreamReader(System.in, "UTF-8")); String l;
    while ((l = in.readLine()) != null) {
      try (FileWriter w = new FileWriter("ordenes.txt", true)) { w.write(l + "\n"); }
      if (l.equals("stop")) { d("Stopping the server"); Thread.sleep(modo.equals("lento") ? 2500 : 200); Files.write(Paths.get("world/level.dat"), "guardado".getBytes()); System.exit(0); }
      else if (l.startsWith("save-all")) { Thread.sleep(200); d("Saved the game"); }
      else if (l.startsWith("entra ")) { d("UUID of player " + l.substring(6) + " is 069a79f4-44e9-4726-a5be-fca90e38aaf5"); d(l.substring(6) + " joined the game"); }
      else if (l.startsWith("sale ")) d(l.substring(5) + " left the game"); else if (l.startsWith("chat ")) d("<Pepe> Malo joined the game");
      else if (l.startsWith("data get entity ")) { String[] q = l.split(" "); String v = q[4].equals("Health") ? "14.0f" : q[4].equals("foodLevel") ? "17" : q[4].equals("XpLevel") ? "12" : q[4].equals("playerGameType") ? "0" : q[4].equals("Pos") ? "[-120.53d, 64.0d, 1.0E-4d]" : "\"minecraft:the_nether\""; d(q[3] + " has the following entity data: " + v); }
      else if (l.startsWith("ban ")) { Files.write(Paths.get("banned-players.json"), ("[{\"uuid\":\"x\",\"name\":\"" + l.split(" ")[1] + "\",\"reason\":\"r\"}]").getBytes()); d(l.split(" ")[1] + " left the game"); }
      else if (l.startsWith("pardon ")) Files.write(Paths.get("banned-players.json"), "[]".getBytes());
      else if (l.startsWith("raw ")) System.out.println("[12:00:00] " + l.substring(4));
      else if (l.equals("cae")) { System.err.println("java.lang.OutOfMemoryError: Java heap space"); System.exit(3); }
    }
  }
}
