from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

T = TypeVar("T", bound="BlackBoxDiffStat")

_WIRE_NAMES = camel_names(
    "Files",
    "Insertions",
    "Deletions",
    "TopPaths",
)


@_attrs_define
class BlackBoxDiffStat:
    """
    Attributes:
        files (int):
        insertions (int):
        deletions (int):
        top_paths (list[str]):
    """

    files: int
    insertions: int
    deletions: int
    top_paths: list[str]
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        files = self.files

        insertions = self.insertions

        deletions = self.deletions

        top_paths = self.top_paths

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Files": files,
                "Insertions": insertions,
                "Deletions": deletions,
                "TopPaths": top_paths,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        files = d.pop("Files")

        insertions = d.pop("Insertions")

        deletions = d.pop("Deletions")

        top_paths = cast(list[str], d.pop("TopPaths"))

        black_box_diff_stat = cls(
            files=files,
            insertions=insertions,
            deletions=deletions,
            top_paths=top_paths,
        )

        black_box_diff_stat.additional_properties = d
        return black_box_diff_stat

    @property
    def additional_keys(self) -> list[str]:
        return list(self.additional_properties.keys())

    def __getitem__(self, key: str) -> Any:
        return self.additional_properties[key]

    def __setitem__(self, key: str, value: Any) -> None:
        self.additional_properties[key] = value

    def __delitem__(self, key: str) -> None:
        del self.additional_properties[key]

    def __contains__(self, key: str) -> bool:
        return key in self.additional_properties
