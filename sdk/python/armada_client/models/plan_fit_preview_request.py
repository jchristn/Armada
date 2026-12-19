from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.architect_plan_input import ArchitectPlanInput


T = TypeVar("T", bound="PlanFitPreviewRequest")

_WIRE_NAMES = camel_names(
    "Plan",
    "VesselId",
    "Executive",
)


@_attrs_define
class PlanFitPreviewRequest:
    """
    Attributes:
        plan (ArchitectPlanInput | None | Unset):
        vessel_id (None | str | Unset):
        executive (None | str | Unset):
    """

    plan: ArchitectPlanInput | None | Unset = UNSET
    vessel_id: None | str | Unset = UNSET
    executive: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.architect_plan_input import ArchitectPlanInput  # noqa: PLC0415

        plan: dict[str, Any] | None | Unset
        if isinstance(self.plan, Unset):
            plan = UNSET
        elif isinstance(self.plan, ArchitectPlanInput):
            plan = self.plan.to_dict()
        else:
            plan = self.plan

        vessel_id: None | str | Unset
        if isinstance(self.vessel_id, Unset):
            vessel_id = UNSET
        else:
            vessel_id = self.vessel_id

        executive: None | str | Unset
        if isinstance(self.executive, Unset):
            executive = UNSET
        else:
            executive = self.executive

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if plan is not UNSET:
            field_dict["Plan"] = plan
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id
        if executive is not UNSET:
            field_dict["Executive"] = executive

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.architect_plan_input import ArchitectPlanInput  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_plan(data: object) -> ArchitectPlanInput | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                plan_type_0 = ArchitectPlanInput.from_dict(data)

                return plan_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(ArchitectPlanInput | None | Unset, data)

        plan = _parse_plan(d.pop("Plan", UNSET))

        def _parse_vessel_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        vessel_id = _parse_vessel_id(d.pop("VesselId", UNSET))

        def _parse_executive(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        executive = _parse_executive(d.pop("Executive", UNSET))

        plan_fit_preview_request = cls(
            plan=plan,
            vessel_id=vessel_id,
            executive=executive,
        )

        plan_fit_preview_request.additional_properties = d
        return plan_fit_preview_request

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
