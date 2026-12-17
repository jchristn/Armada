from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.black_box_diff_field import BlackBoxDiffField


T = TypeVar("T", bound="BlackBoxAttemptDiff")

_WIRE_NAMES = camel_names(
    "EntryId",
    "OtherEntryId",
    "SameMission",
    "Attempt",
    "OtherAttempt",
    "SameFingerprint",
    "Differences",
    "DifferenceCount",
    "FilesOnlyInEntry",
    "FilesOnlyInEntryCount",
    "FilesOnlyInOther",
    "FilesOnlyInOtherCount",
    "FilesInBothCount",
    "ChangedFilesKnown",
)


@_attrs_define
class BlackBoxAttemptDiff:
    """
    Attributes:
        entry_id (str):
        other_entry_id (str):
        same_mission (bool):
        attempt (int):
        other_attempt (int):
        same_fingerprint (bool):
        differences (list[BlackBoxDiffField]):
        difference_count (int):
        files_only_in_entry (list[str]):
        files_only_in_entry_count (int):
        files_only_in_other (list[str]):
        files_only_in_other_count (int):
        files_in_both_count (int):
        changed_files_known (bool):
    """

    entry_id: str
    other_entry_id: str
    same_mission: bool
    attempt: int
    other_attempt: int
    same_fingerprint: bool
    differences: list[BlackBoxDiffField]
    difference_count: int
    files_only_in_entry: list[str]
    files_only_in_entry_count: int
    files_only_in_other: list[str]
    files_only_in_other_count: int
    files_in_both_count: int
    changed_files_known: bool
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        entry_id = self.entry_id

        other_entry_id = self.other_entry_id

        same_mission = self.same_mission

        attempt = self.attempt

        other_attempt = self.other_attempt

        same_fingerprint = self.same_fingerprint

        differences = []
        for differences_item_data in self.differences:
            differences_item = differences_item_data.to_dict()
            differences.append(differences_item)

        difference_count = self.difference_count

        files_only_in_entry = self.files_only_in_entry

        files_only_in_entry_count = self.files_only_in_entry_count

        files_only_in_other = self.files_only_in_other

        files_only_in_other_count = self.files_only_in_other_count

        files_in_both_count = self.files_in_both_count

        changed_files_known = self.changed_files_known

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "EntryId": entry_id,
                "OtherEntryId": other_entry_id,
                "SameMission": same_mission,
                "Attempt": attempt,
                "OtherAttempt": other_attempt,
                "SameFingerprint": same_fingerprint,
                "Differences": differences,
                "DifferenceCount": difference_count,
                "FilesOnlyInEntry": files_only_in_entry,
                "FilesOnlyInEntryCount": files_only_in_entry_count,
                "FilesOnlyInOther": files_only_in_other,
                "FilesOnlyInOtherCount": files_only_in_other_count,
                "FilesInBothCount": files_in_both_count,
                "ChangedFilesKnown": changed_files_known,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.black_box_diff_field import BlackBoxDiffField  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        entry_id = d.pop("EntryId")

        other_entry_id = d.pop("OtherEntryId")

        same_mission = d.pop("SameMission")

        attempt = d.pop("Attempt")

        other_attempt = d.pop("OtherAttempt")

        same_fingerprint = d.pop("SameFingerprint")

        differences = []
        _differences = d.pop("Differences")
        for differences_item_data in _differences:
            differences_item = BlackBoxDiffField.from_dict(differences_item_data)

            differences.append(differences_item)

        difference_count = d.pop("DifferenceCount")

        files_only_in_entry = cast(list[str], d.pop("FilesOnlyInEntry"))

        files_only_in_entry_count = d.pop("FilesOnlyInEntryCount")

        files_only_in_other = cast(list[str], d.pop("FilesOnlyInOther"))

        files_only_in_other_count = d.pop("FilesOnlyInOtherCount")

        files_in_both_count = d.pop("FilesInBothCount")

        changed_files_known = d.pop("ChangedFilesKnown")

        black_box_attempt_diff = cls(
            entry_id=entry_id,
            other_entry_id=other_entry_id,
            same_mission=same_mission,
            attempt=attempt,
            other_attempt=other_attempt,
            same_fingerprint=same_fingerprint,
            differences=differences,
            difference_count=difference_count,
            files_only_in_entry=files_only_in_entry,
            files_only_in_entry_count=files_only_in_entry_count,
            files_only_in_other=files_only_in_other,
            files_only_in_other_count=files_only_in_other_count,
            files_in_both_count=files_in_both_count,
            changed_files_known=changed_files_known,
        )

        black_box_attempt_diff.additional_properties = d
        return black_box_attempt_diff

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
