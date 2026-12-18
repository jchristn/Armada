from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.lent_approval import LentApproval


T = TypeVar("T", bound="LentApprovals")

_WIRE_NAMES = camel_names(
    "CredentialId",
    "Approvals",
)


@_attrs_define
class LentApprovals:
    """
    Attributes:
        credential_id (str):
        approvals (list[LentApproval]):
    """

    credential_id: str
    approvals: list[LentApproval]
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        credential_id = self.credential_id

        approvals = []
        for approvals_item_data in self.approvals:
            approvals_item = approvals_item_data.to_dict()
            approvals.append(approvals_item)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "CredentialId": credential_id,
                "Approvals": approvals,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.lent_approval import LentApproval  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        credential_id = d.pop("CredentialId")

        approvals = []
        _approvals = d.pop("Approvals")
        for approvals_item_data in _approvals:
            approvals_item = LentApproval.from_dict(approvals_item_data)

            approvals.append(approvals_item)

        lent_approvals = cls(
            credential_id=credential_id,
            approvals=approvals,
        )

        lent_approvals.additional_properties = d
        return lent_approvals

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
