from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.containment_statement import ContainmentStatement
    from ..models.secret_grant import SecretGrant
    from ..models.secret_grant_run import SecretGrantRun


T = TypeVar("T", bound="SecretGrantPreview")

_WIRE_NAMES = camel_names(
    "Summary",
    "Runs",
    "ReceivingRuns",
    "Later",
    "Warnings",
    "WarningKeys",
    "Grant",
    "Refusal",
    "Containment",
)


@_attrs_define
class SecretGrantPreview:
    """
    Attributes:
        summary (str):
        runs (list[SecretGrantRun]):
        receiving_runs (int):
        later (str):
        warnings (list[str]):
        warning_keys (list[str]):
        grant (None | SecretGrant | Unset):
        refusal (None | str | Unset):
        containment (ContainmentStatement | None | Unset):
    """

    summary: str
    runs: list[SecretGrantRun]
    receiving_runs: int
    later: str
    warnings: list[str]
    warning_keys: list[str]
    grant: None | SecretGrant | Unset = UNSET
    refusal: None | str | Unset = UNSET
    containment: ContainmentStatement | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.containment_statement import ContainmentStatement  # noqa: PLC0415
        from ..models.secret_grant import SecretGrant  # noqa: PLC0415

        summary = self.summary

        runs = []
        for runs_item_data in self.runs:
            runs_item = runs_item_data.to_dict()
            runs.append(runs_item)

        receiving_runs = self.receiving_runs

        later = self.later

        warnings = self.warnings

        warning_keys = self.warning_keys

        grant: dict[str, Any] | None | Unset
        if isinstance(self.grant, Unset):
            grant = UNSET
        elif isinstance(self.grant, SecretGrant):
            grant = self.grant.to_dict()
        else:
            grant = self.grant

        refusal: None | str | Unset
        if isinstance(self.refusal, Unset):
            refusal = UNSET
        else:
            refusal = self.refusal

        containment: dict[str, Any] | None | Unset
        if isinstance(self.containment, Unset):
            containment = UNSET
        elif isinstance(self.containment, ContainmentStatement):
            containment = self.containment.to_dict()
        else:
            containment = self.containment

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Summary": summary,
                "Runs": runs,
                "ReceivingRuns": receiving_runs,
                "Later": later,
                "Warnings": warnings,
                "WarningKeys": warning_keys,
            }
        )
        if grant is not UNSET:
            field_dict["Grant"] = grant
        if refusal is not UNSET:
            field_dict["Refusal"] = refusal
        if containment is not UNSET:
            field_dict["Containment"] = containment

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.containment_statement import ContainmentStatement  # noqa: PLC0415
        from ..models.secret_grant import SecretGrant  # noqa: PLC0415
        from ..models.secret_grant_run import SecretGrantRun  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        summary = d.pop("Summary")

        runs = []
        _runs = d.pop("Runs")
        for runs_item_data in _runs:
            runs_item = SecretGrantRun.from_dict(runs_item_data)

            runs.append(runs_item)

        receiving_runs = d.pop("ReceivingRuns")

        later = d.pop("Later")

        warnings = cast(list[str], d.pop("Warnings"))

        warning_keys = cast(list[str], d.pop("WarningKeys"))

        def _parse_grant(data: object) -> None | SecretGrant | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                grant_type_0 = SecretGrant.from_dict(data)

                return grant_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | SecretGrant | Unset, data)

        grant = _parse_grant(d.pop("Grant", UNSET))

        def _parse_refusal(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        refusal = _parse_refusal(d.pop("Refusal", UNSET))

        def _parse_containment(data: object) -> ContainmentStatement | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                containment_type_0 = ContainmentStatement.from_dict(data)

                return containment_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(ContainmentStatement | None | Unset, data)

        containment = _parse_containment(d.pop("Containment", UNSET))

        secret_grant_preview = cls(
            summary=summary,
            runs=runs,
            receiving_runs=receiving_runs,
            later=later,
            warnings=warnings,
            warning_keys=warning_keys,
            grant=grant,
            refusal=refusal,
            containment=containment,
        )

        secret_grant_preview.additional_properties = d
        return secret_grant_preview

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
