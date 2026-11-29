Descripción del proyecto

Este proyecto busca encontrar una ruta para recoger y entregar varios paquetes utilizando un mapa representado mediante un grafo. El sistema recibe información sobre las ubicaciones y las conexiones entre ellas, además de los paquetes que deben transportarse.

Su objetivo es determinar en qué orden visitar los puntos de recogida y entrega, procurando recorrer la menor distancia posible mediante los caminos disponibles. Para resolverlo se utiliza el algoritmo de Dijkstra y una estrategia de planificación llamada heurística voraz o vecino más cercano.

Funcionamiento general

El funcionamiento general se divide en cinco etapas:

Lectura de información: se cargan los datos del grafo y los paquetes desde los archivos.
Construcción del mapa: se representan las ubicaciones y las conexiones entre ellas.
Cálculo de distancias: se utiliza Dijkstra para conocer las distancias más cortas entre ubicaciones.
Planificación de la ruta: se selecciona la parada válida más cercana desde la ubicación actual.
Presentación del resultado: se muestra el orden de las paradas, los caminos recorridos y la distancia total.

Esto permite representar diferentes condiciones de circulación.

Algoritmos utilizados
Dijkstra

Se utiliza para encontrar el camino de menor distancia entre dos ubicaciones.

Por ejemplo, si existen diferentes caminos para llegar desde una ubicación A hasta una ubicación B, Dijkstra permite determinar cuál tiene la menor distancia acumulada.

Heurística voraz: vecino más cercano

Es la estrategia utilizada para decidir el orden de las paradas.

Desde la ubicación actual se buscan las paradas válidas y se selecciona la que tenga la menor distancia.

Una parada válida puede ser:

Recoger un paquete que todavía no se ha recogido.
Entregar un paquete que ya se encuentra recogido.

El procedimiento se repite hasta completar todas las entregas.

Esta estrategia es sencilla y permite obtener una ruta válida cuando todas las paradas necesarias son alcanzables.

Gestión del estado de los paquetes

El sistema utiliza dos conjuntos para controlar el estado de los paquetes:

remainingPickups: contiene los paquetes que todavía deben recogerse.
carried: contiene los paquetes que ya fueron recogidos y todavía no se han entregado.

Cuando se recoge un paquete:

Se elimina de remainingPickups.
Se agrega a carried.

Cuando se entrega un paquete:

Se elimina de carried.

De esta manera, el sistema evita programar una entrega antes de su correspondiente recogida.

Resultado de la planificación

La clase PlannedRoute almacena:

La ubicación inicial.
Las paradas que deben visitarse.
Los puntos de origen de cada recorrido.
Las distancias de cada segmento.
Los caminos encontrados.
La distancia total del recorrido.

Esto permite conocer tanto el orden de las actividades como los caminos utilizados para desplazarse.

Salida del sistema

Al finalizar la planificación, el sistema muestra:

La posición inicial del domiciliario.
La cantidad de paquetes.
La cantidad de ubicaciones.
La cantidad de calles.
El orden de las paradas.
Las acciones realizadas en cada parada (recoger o entregar).
El camino seguido entre ubicaciones.
La distancia recorrida en cada segmento.
La distancia total del recorrido.

Finalmente, se confirma que todos los paquetes fueron recogidos y entregados.

Conclusión

El proyecto combina la representación de mapas mediante grafos, el cálculo de caminos mínimos con Dijkstra y la planificación de recogidas y entregas mediante una heurística voraz.

La solución permite organizar el transporte de varios paquetes respetando las condiciones de recogida y entrega.

Además, proporciona una primera ruta que puede utilizarse como referencia para evaluar y comparar estrategias de planificación más avanzadas.
