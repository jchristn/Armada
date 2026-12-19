Original request for this change:

Add `page_count(total, size)` to `ledger/paging.py`. It returns how many pages `page` gives for a list of `total` items. No items is 0 pages, and the size is lowered to `MAX_PAGE_SIZE` as `page` does.
