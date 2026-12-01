import unittest

from ttlcache import TTLCache
from ttlcache.cache import TTLCache as Direct


class Clock:
    def __init__(self):
        self.now = 1000.0

    def __call__(self):
        return self.now


class TTLCacheAcceptance(unittest.TestCase):
    def setUp(self):
        self.clock = Clock()

    def test_same_class(self):
        self.assertIs(TTLCache, Direct)

    def test_validation(self):
        with self.assertRaises(ValueError):
            TTLCache(0, 10)
        with self.assertRaises(ValueError):
            TTLCache(1, 0)

    def test_get_put_default(self):
        cache = TTLCache(2, 10, clock=self.clock)
        cache.put("a", 1)
        self.assertEqual(1, cache.get("a"))
        self.assertEqual("d", cache.get("zz", "d"))
        self.assertIsNone(cache.get("zz"))

    def test_expiry_boundary_and_no_extension_on_read(self):
        cache = TTLCache(2, 10, clock=self.clock)
        cache.put("a", 1)
        self.clock.now += 9.99
        self.assertEqual(1, cache.get("a"))
        self.clock.now += 0.01
        self.assertNotIn("a", cache)
        self.assertIsNone(cache.get("a"))
        self.assertEqual(0, len(cache))

    def test_put_restarts_expiry(self):
        cache = TTLCache(2, 10, clock=self.clock)
        cache.put("a", 1)
        self.clock.now += 8
        cache.put("a", 2)
        self.clock.now += 8
        self.assertEqual(2, cache.get("a"))

    def test_lru_eviction_and_count(self):
        cache = TTLCache(2, 100, clock=self.clock)
        cache.put("a", 1)
        cache.put("b", 2)
        cache.get("a")
        cache.put("c", 3)
        self.assertIn("a", cache)
        self.assertNotIn("b", cache)
        self.assertEqual(1, cache.evictions)
        self.assertEqual(2, len(cache))

    def test_contains_does_not_touch_recency(self):
        cache = TTLCache(2, 100, clock=self.clock)
        cache.put("a", 1)
        cache.put("b", 2)
        self.assertIn("a", cache)
        cache.put("c", 3)
        self.assertNotIn("a", cache)

    def test_expired_dropped_before_eviction(self):
        cache = TTLCache(2, 10, clock=self.clock)
        cache.put("old", 1)
        self.clock.now += 5
        cache.put("b", 2)
        self.clock.now += 6
        cache.put("c", 3)
        self.assertIn("b", cache)
        self.assertIn("c", cache)
        self.assertEqual(0, cache.evictions)

    def test_evictions_read_only(self):
        cache = TTLCache(1, 10, clock=self.clock)
        with self.assertRaises(AttributeError):
            cache.evictions = 5


if __name__ == "__main__":
    unittest.main()
