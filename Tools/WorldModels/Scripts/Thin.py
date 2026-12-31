# Leaves out trees and bushes that stand closest together, until only a share of them is left. Rows of trees stay even.
# City.py uses it for every new CityPlan.json. The menu UAV Simulator > World > Thin Out Trees does the same with prefabs.
TREES, BUSHES = 0.45, 0.40                                       # share that stays
def thin(items, trees=TREES, bushes=BUSHES):
    gone = set()
    for start, share in (("Tree", trees), ("Bush", bushes)):
        group = [i for i, q in enumerate(items) if q["kind"].startswith(start)]
        wanted = round(len(group) * share)
        while len(group) > wanted:
            near = lambda i: min([(items[i]["x"] - items[k]["x"]) ** 2 + (items[i]["y"] - items[k]["y"]) ** 2 for k in group if k != i] or [1e9])
            out = min(group, key=lambda i: (round(near(i), 1), items[i]["scale"][2])); group.remove(out); gone.add(out)
    return [q for i, q in enumerate(items) if i not in gone]
