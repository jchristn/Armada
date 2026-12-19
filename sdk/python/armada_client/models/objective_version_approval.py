from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names, utc_text

T = TypeVar("T", bound="ObjectiveVersionApproval")

_WIRE_NAMES = camel_names(
    "ObjectiveId",
    "TenantId",
    "Version",
    "ApprovedByUserId",
    "ApprovedUtc",
)


@_attrs_define
class ObjectiveVersionApproval:
    """
    Attributes:
        objective_id (str):
        tenant_id (str):
        version (str):
        approved_by_user_id (str):
        approved_utc (datetime.datetime):
    """

    objective_id: str
    tenant_id: str
    version: str
    approved_by_user_id: str
    approved_utc: datetime.datetime
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        objective_id = self.objective_id

        tenant_id = self.tenant_id

        version = self.version

        approved_by_user_id = self.approved_by_user_id

        approved_utc = utc_text(self.approved_utc)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "ObjectiveId": objective_id,
                "TenantId": tenant_id,
                "Version": version,
                "ApprovedByUserId": approved_by_user_id,
                "ApprovedUtc": approved_utc,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        objective_id = d.pop("ObjectiveId")

        tenant_id = d.pop("TenantId")

        version = d.pop("Version")

        approved_by_user_id = d.pop("ApprovedByUserId")

        approved_utc = datetime.datetime.fromisoformat(d.pop("ApprovedUtc"))

        objective_version_approval = cls(
            objective_id=objective_id,
            tenant_id=tenant_id,
            version=version,
            approved_by_user_id=approved_by_user_id,
            approved_utc=approved_utc,
        )

        objective_version_approval.additional_properties = d
        return objective_version_approval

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
