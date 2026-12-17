from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.usage_snapshot_view import UsageSnapshotView


T = TypeVar("T", bound="RuntimeLoginUsage")

_WIRE_NAMES = camel_names(
    "LoginId",
    "CaptainIds",
    "Snapshots",
    "EvaluatedUtc",
)


@_attrs_define
class RuntimeLoginUsage:
    """
    Attributes:
        login_id (str):
        captain_ids (list[str]):
        snapshots (list[UsageSnapshotView]):
        evaluated_utc (datetime.datetime):
    """

    login_id: str
    captain_ids: list[str]
    snapshots: list[UsageSnapshotView]
    evaluated_utc: datetime.datetime
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        login_id = self.login_id

        captain_ids = self.captain_ids

        snapshots = []
        for snapshots_item_data in self.snapshots:
            snapshots_item = snapshots_item_data.to_dict()
            snapshots.append(snapshots_item)

        evaluated_utc = utc_text(self.evaluated_utc)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "LoginId": login_id,
                "CaptainIds": captain_ids,
                "Snapshots": snapshots,
                "EvaluatedUtc": evaluated_utc,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.usage_snapshot_view import UsageSnapshotView  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        login_id = d.pop("LoginId")

        captain_ids = cast(list[str], d.pop("CaptainIds"))

        snapshots = []
        _snapshots = d.pop("Snapshots")
        for snapshots_item_data in _snapshots:
            snapshots_item = UsageSnapshotView.from_dict(snapshots_item_data)

            snapshots.append(snapshots_item)

        evaluated_utc = datetime.datetime.fromisoformat(d.pop("EvaluatedUtc"))

        runtime_login_usage = cls(
            login_id=login_id,
            captain_ids=captain_ids,
            snapshots=snapshots,
            evaluated_utc=evaluated_utc,
        )

        runtime_login_usage.additional_properties = d
        return runtime_login_usage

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
