import java.nio.file.*; import java.util.*;
/** lee un config.yml con el mismo lector que lleva TAB dentro y dice lo que entiende: java -cp TAB.jar;. LeeYml config.yml */
public class LeeYml {
  @SuppressWarnings("unchecked") public static void main(String[] a) throws Exception {
    Class<?> c = null; for (String n : new String[] { "me.neznamy.tab.libs.org.yaml.snakeyaml.Yaml", "org.yaml.snakeyaml.Yaml" }) try { c = Class.forName(n); break; } catch (ClassNotFoundException e) { }
    Map<String, Object> m = (Map<String, Object>) c.getMethod("load", String.class).invoke(c.getConstructor().newInstance(), new String(Files.readAllBytes(Paths.get(a[0])), "UTF-8"));
    Map<String, Object> h = (Map<String, Object>) m.get("header-footer"); if (h.get("designs") != null) h = (Map<String, Object>) ((Map<String, Object>) h.get("designs")).get("default");
    StringBuilder s = new StringBuilder("claves=" + m.size() + " arriba=" + h.get("header") + " abajo=" + h.get("footer")); for (String k : new String[] { "tablist-name-formatting", "scoreboard-teams", "playerlist-objective" }) s.append(" " + k + "=" + ((Map<String, Object>) m.get(k)).get("enabled"));
    System.out.write((s + " hora=" + ((Map<String, Object>) m.get("placeholders")).get("time-format") + "\n").getBytes("UTF-8")); System.out.flush();
  }
}
